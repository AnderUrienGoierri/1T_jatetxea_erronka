package eus.goierri.jatetxea.komandera.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Send
import androidx.compose.material.icons.filled.Close
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.window.Dialog
import androidx.compose.ui.window.DialogProperties
import eus.goierri.jatetxea.komandera.data.api.ApiClient
import eus.goierri.jatetxea.komandera.data.model.LangileaDto
import eus.goierri.jatetxea.komandera.ui.state.AppPreferences
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.io.OutputStreamWriter
import java.io.PrintWriter
import java.net.InetSocketAddress
import java.net.Socket
import java.net.URI

data class TcpChatMsg(
    val id: String,
    val roomId: String,
    val senderId: String,
    val senderName: String,
    val senderRole: String,
    val time: String,
    val content: String,
    val isSystem: Boolean = false
)

@Composable
fun TxataDialog(
    langilea: LangileaDto,
    onDismiss: () -> Unit
) {
    val scope = rememberCoroutineScope()
    var connected by remember { mutableStateOf(false) }
    var statusText by remember { mutableStateOf("TCP :5555 konektatzen...") }
    var activeRoom by remember { mutableStateOf("OROKORRA") }
    var allowedRooms by remember { mutableStateOf(listOf("OROKORRA", "ZERBITZARIAK")) }
    val messagesByRoom = remember { mutableStateMapOf<String, List<TcpChatMsg>>() }
    var inputText by remember { mutableStateOf("") }

    var socketRef by remember { mutableStateOf<Socket?>(null) }
    var writerRef by remember { mutableStateOf<PrintWriter?>(null) }
    val listState = rememberLazyListState()

    val chatHost = remember {
        try {
            val host = URI(ApiClient.baseUrl).host
            if (!host.isNullOrBlank()) host else "192.168.20.5"
        } catch (_: Exception) {
            "192.168.20.5"
        }
    }

    fun sendJson(obj: JSONObject) {
        val w = writerRef ?: return
        scope.launch(Dispatchers.IO) {
            try {
                synchronized(w) { w.println(obj.toString()) }
            } catch (_: Exception) { }
        }
    }

    fun parseMsg(obj: JSONObject, isSystem: Boolean): TcpChatMsg {
        val ts = obj.optString("timestamp", "")
        val shortTime = if (ts.length >= 16) ts.substring(11, 16) else ts
        return TcpChatMsg(
            id = obj.optString("messageId", "${System.nanoTime()}"),
            roomId = obj.optString("roomId", activeRoom),
            senderId = obj.optString("senderId", ""),
            senderName = obj.optString("senderName", obj.optString("senderId", "")),
            senderRole = obj.optString("senderRole", ""),
            time = shortTime,
            content = obj.optString("content", ""),
            isSystem = isSystem
        )
    }

    DisposableEffect(Unit) {
        val job = scope.launch(Dispatchers.IO) {
            try {
                val sock = Socket()
                sock.connect(InetSocketAddress(chatHost, 5555), 3500)
                sock.tcpNoDelay = true
                val reader = BufferedReader(InputStreamReader(sock.getInputStream(), Charsets.UTF_8))
                val writer = PrintWriter(OutputStreamWriter(sock.getOutputStream(), Charsets.UTF_8), true)
                socketRef = sock
                writerRef = writer

                val pin = AppPreferences.unekoPina
                if (pin.isBlank()) {
                    withContext(Dispatchers.Main) {
                        connected = false
                        statusText = "Saioa ez dago autentifikatuta (PIN falta da)."
                    }
                    try { sock.close() } catch (_: Exception) { }
                    return@launch
                }
                val auth = JSONObject().apply {
                    put("type", "AUTH_1T")
                    put("mode", "JATETXEA_1T")
                    put("username", langilea.erabiltzailea)
                    put("password", pin)
                }
                synchronized(writer) { writer.println(auth.toString()) }

                while (true) {
                    val line = reader.readLine() ?: break
                    if (line.isBlank()) continue
                    val root = JSONObject(line)
                    val type = root.optString("type", "")
                    withContext(Dispatchers.Main) {
                        when (type) {
                            "AUTH_OK" -> {
                                connected = true
                                statusText = "Konektatuta ($chatHost:5555)"
                                val arr = root.optJSONArray("allowedRooms")
                                if (arr != null && arr.length() > 0) {
                                    allowedRooms = List(arr.length()) { arr.getString(it) }
                                    if (!allowedRooms.contains(activeRoom)) {
                                        activeRoom = allowedRooms.first()
                                    }
                                }
                                sendJson(JSONObject().apply {
                                    put("type", "HISTORY_REQ")
                                    put("mode", "JATETXEA_1T")
                                    put("roomId", activeRoom)
                                })
                            }
                            "AUTH_ERROR" -> {
                                connected = false
                                statusText = root.optString("errorMessage", "Autentifikazio errorea")
                            }
                            "HISTORY_RES" -> {
                                val rId = root.optString("roomId", activeRoom)
                                val arr = root.optJSONArray("history")
                                val list = mutableListOf<TcpChatMsg>()
                                if (arr != null) {
                                    for (i in 0 until arr.length()) {
                                        list.add(parseMsg(arr.getJSONObject(i), false))
                                    }
                                }
                                messagesByRoom[rId] = list
                            }
                            "MSG_GROUP" -> {
                                val msg = parseMsg(root, false)
                                val current = messagesByRoom[msg.roomId].orEmpty()
                                messagesByRoom[msg.roomId] = current + msg
                            }
                            "SYSTEM_NOTICE" -> {
                                val msg = parseMsg(root, true)
                                val rId = msg.roomId.ifBlank { activeRoom }
                                val current = messagesByRoom[rId].orEmpty()
                                messagesByRoom[rId] = current + msg
                            }
                        }
                    }
                }
            } catch (e: Exception) {
                withContext(Dispatchers.Main) {
                    connected = false
                    statusText = "Ezin konektatu $chatHost:5555 (${e.localizedMessage ?: "Errorea"})"
                }
            }
        }
        onDispose {
            job.cancel()
            val w = writerRef
            val s = socketRef
            writerRef = null
            socketRef = null
            CoroutineScope(Dispatchers.IO).launch {
                try {
                    if (w != null) {
                        synchronized(w) { w.println("{\"type\":\"DISCONNECT\"}") }
                    }
                } catch (_: Exception) { }
                try {
                    s?.close()
                } catch (_: Exception) { }
            }
        }
    }

    val currentMessages = messagesByRoom[activeRoom].orEmpty()
    LaunchedEffect(currentMessages.size, activeRoom) {
        if (currentMessages.isNotEmpty()) {
            listState.animateScrollToItem(currentMessages.size - 1)
        }
    }

    Dialog(
        onDismissRequest = onDismiss,
        properties = DialogProperties(usePlatformDefaultWidth = false)
    ) {
        Surface(
            modifier = Modifier
                .fillMaxWidth(0.94f)
                .fillMaxHeight(0.86f),
            shape = RoundedCornerShape(20.dp),
            color = MaterialTheme.colorScheme.surface,
            tonalElevation = 6.dp
        ) {
            Column(modifier = Modifier.fillMaxSize().padding(14.dp)) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.SpaceBetween
                ) {
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = AppPreferences.tr("1T Barne Txata (TCP)", "Chat Interno 1T (TCP)", "1T Internal Chat (TCP)"),
                            fontSize = 18.sp,
                            fontWeight = FontWeight.Bold,
                            color = MaterialTheme.colorScheme.primary
                        )
                        Text(
                            text = statusText,
                            fontSize = 12.sp,
                            color = if (connected) Color(0xFF15803D) else MaterialTheme.colorScheme.error
                        )
                    }
                    IconButton(onClick = onDismiss) {
                        Icon(Icons.Default.Close, contentDescription = "Itxi")
                    }
                }

                Spacer(Modifier.height(8.dp))

                LazyRow(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    items(allowedRooms) { room ->
                        val selected = room == activeRoom
                        FilterChip(
                            selected = selected,
                            onClick = {
                                activeRoom = room
                                sendJson(JSONObject().apply {
                                    put("type", "HISTORY_REQ")
                                    put("mode", "JATETXEA_1T")
                                    put("roomId", room)
                                })
                            },
                            label = { Text("# $room", fontSize = 12.sp) }
                        )
                    }
                }

                HorizontalDivider(modifier = Modifier.padding(vertical = 8.dp))

                LazyColumn(
                    state = listState,
                    modifier = Modifier
                        .weight(1f)
                        .fillMaxWidth()
                        .background(MaterialTheme.colorScheme.background, RoundedCornerShape(12.dp))
                        .padding(10.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    items(currentMessages) { msg ->
                        if (msg.isSystem) {
                            Box(modifier = Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                                Text(msg.content, fontSize = 11.sp, color = MaterialTheme.colorScheme.onSurfaceVariant)
                            }
                        } else {
                            val mine = msg.senderId.equals(langilea.erabiltzailea, ignoreCase = true)
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = if (mine) Arrangement.End else Arrangement.Start
                            ) {
                                Surface(
                                    shape = RoundedCornerShape(14.dp),
                                    color = if (mine) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.surface,
                                    border = if (mine) null else BorderStroke(1.dp, MaterialTheme.colorScheme.outline),
                                    modifier = Modifier.widthIn(max = 280.dp)
                                ) {
                                    Column(modifier = Modifier.padding(horizontal = 12.dp, vertical = 8.dp)) {
                                        if (!mine) {
                                            Text(
                                                text = "${msg.senderName} (${msg.senderRole})",
                                                fontSize = 11.sp,
                                                fontWeight = FontWeight.Bold,
                                                color = MaterialTheme.colorScheme.primary
                                            )
                                        }
                                        Text(
                                            text = msg.content,
                                            fontSize = 14.sp,
                                            color = if (mine) Color.White else MaterialTheme.colorScheme.onSurface
                                        )
                                        Text(
                                            text = msg.time,
                                            fontSize = 10.sp,
                                            color = if (mine) Color.White.copy(alpha = 0.8f) else MaterialTheme.colorScheme.onSurfaceVariant,
                                            modifier = Modifier.align(Alignment.End)
                                        )
                                    }
                                }
                            }
                        }
                    }
                }

                Spacer(Modifier.height(8.dp))

                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    OutlinedTextField(
                        value = inputText,
                        onValueChange = { inputText = it },
                        placeholder = { Text(AppPreferences.tr("Idatzi mezua...", "Escribe un mensaje...", "Type a message...")) },
                        singleLine = true,
                        modifier = Modifier.weight(1f),
                        enabled = connected
                    )
                    FilledIconButton(
                        onClick = {
                            val clean = inputText.trim()
                            if (clean.isNotEmpty() && connected) {
                                sendJson(JSONObject().apply {
                                    put("type", "MSG_GROUP")
                                    put("mode", "JATETXEA_1T")
                                    put("roomId", activeRoom)
                                    put("targetId", activeRoom)
                                    put("content", clean)
                                })
                                inputText = ""
                            }
                        },
                        enabled = connected && inputText.isNotBlank()
                    ) {
                        Icon(Icons.AutoMirrored.Filled.Send, contentDescription = "Bidali")
                    }
                }
            }
        }
    }
}
