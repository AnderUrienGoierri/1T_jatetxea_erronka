package eus.goierri.jatetxea.sukaldea.ui.viewmodel

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import eus.goierri.jatetxea.sukaldea.data.api.RetrofitClient
import eus.goierri.jatetxea.sukaldea.data.model.EgoeraUpdateRequest
import eus.goierri.jatetxea.sukaldea.data.model.Eskaera
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import retrofit2.HttpException
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

data class SukaldeaUiState(
    val isLoading: Boolean = false,
    val eskaerak: List<Eskaera> = emptyList(),
    val historiala: List<Eskaera> = emptyList(),
    val isOnline: Boolean = false,
    val errorea: String? = null,
    val azkenFreskatzea: String = "--:--:--",
    val unekoFiltroa: String = "Guztiak", // "Guztiak", "Sukaldean", "Prestatua", "Historiala"
    val serverUrl: String = RetrofitClient.serverBaseUrl
)

class SukaldeaViewModel : ViewModel() {

    private val _uiState = MutableStateFlow(SukaldeaUiState())
    val uiState: StateFlow<SukaldeaUiState> = _uiState.asStateFlow()

    private var pollingJob: Job? = null
    private val fetchMutex = Mutex()
    private val timeFormatter = SimpleDateFormat("HH:mm:ss", Locale.getDefault())

    init {
        _uiState.update { it.copy(serverUrl = RetrofitClient.serverBaseUrl) }
        hasieratuPolling()
    }

    fun sinkronizatuUrl() {
        _uiState.update { it.copy(serverUrl = RetrofitClient.serverBaseUrl) }
    }

    fun hasieratuPolling() {
        pollingJob?.cancel()
        pollingJob = viewModelScope.launch {
            while (isActive) {
                kargatuEskaerakSuspend()
                delay(4000)
            }
        }
    }

    fun kargatuEskaerak() {
        viewModelScope.launch {
            kargatuEskaerakSuspend()
        }
    }

    private suspend fun kargatuEskaerakSuspend() {
        if (!fetchMutex.tryLock()) return
        try {
            val erantzuna = RetrofitClient.apiService.lortuEskaerak()
            val zerrenda = erantzuna.dataList ?: erantzuna.valueList ?: emptyList()

            val aktiboak = mutableListOf<Eskaera>()
            val historialaList = mutableListOf<Eskaera>()

            for (e in zerrenda) {
                if (e.egoera.equals("Ezeztatua", ignoreCase = true)) continue

                val osoa = if (e.lerroak.isNotEmpty()) {
                    e
                } else {
                    try {
                        val xehe = RetrofitClient.apiService.lortuEskaeraXehetasunak(e.id)
                        xehe.data ?: e
                    } catch (_: Exception) {
                        e
                    }
                }

                val sukaldekoLerroak = osoa.lerroak.filter { it.isSukaldekoa }
                if (sukaldekoLerroak.isEmpty()) continue

                val sukaldeEskaera = osoa.copy(lerroak = sukaldekoLerroak)
                if (e.egoera.equals("Zerbitzatua", ignoreCase = true) ||
                    e.egoera.equals("Kobratua", ignoreCase = true)
                ) {
                    historialaList.add(sukaldeEskaera)
                } else {
                    aktiboak.add(sukaldeEskaera)
                }
            }

            val ordua = timeFormatter.format(Date())
            _uiState.update {
                it.copy(
                    isLoading = false,
                    eskaerak = aktiboak,
                    historiala = historialaList.sortedByDescending { h -> h.id },
                    isOnline = true,
                    errorea = null,
                    azkenFreskatzea = ordua
                )
            }
        } catch (ex: HttpException) {
            _uiState.update {
                it.copy(
                    isLoading = false,
                    isOnline = false,
                    errorea = "HTTP ${ex.code()}: ${ex.message()}"
                )
            }
        } catch (ex: Exception) {
            _uiState.update {
                it.copy(
                    isLoading = false,
                    isOnline = false,
                    errorea = ex.localizedMessage ?: "Konexio errorea"
                )
            }
        } finally {
            fetchMutex.unlock()
        }
    }

    fun markatuLerroaEginda(lerroId: Int, egoeraBerria: String = "Prestatua") {
        viewModelScope.launch {
            try {
                val res = RetrofitClient.apiService.eguneratuLerroEgoera(
                    lerroId = lerroId,
                    body = EgoeraUpdateRequest(egoeraBerria)
                )
                if (res.isSuccessful) {
                    kargatuEskaerakSuspend()
                } else {
                    _uiState.update {
                        it.copy(errorea = "Errorea platera eguneratzean (HTTP ${res.code()})")
                    }
                }
            } catch (ex: Exception) {
                _uiState.update { it.copy(errorea = "Errorea platera eguneratzean: ${ex.message}") }
            }
        }
    }

    fun markatuEskaeraEginda(eskaeraId: Int, egoeraBerria: String = "Prestatua") {
        viewModelScope.launch {
            try {
                val res = RetrofitClient.apiService.eguneratuEskaeraEgoera(
                    eskaeraId = eskaeraId,
                    body = EgoeraUpdateRequest(egoeraBerria)
                )
                if (res.isSuccessful) {
                    kargatuEskaerakSuspend()
                } else {
                    _uiState.update {
                        it.copy(errorea = "Errorea eskaera eguneratzean (HTTP ${res.code()})")
                    }
                }
            } catch (ex: Exception) {
                _uiState.update { it.copy(errorea = "Errorea eskaera eguneratzean: ${ex.message}") }
            }
        }
    }

    fun garbituPrestatutakoak() {
        viewModelScope.launch {
            val prestatuak = _uiState.value.eskaerak.filter { e ->
                e.egoera.equals("Prestatua", ignoreCase = true) ||
                    (e.lerroak.isNotEmpty() && e.lerroak.all { it.isEginda })
            }
            var firstError: String? = null
            for (e in prestatuak) {
                try {
                    val res = RetrofitClient.apiService.eguneratuEskaeraEgoera(
                        eskaeraId = e.id,
                        body = EgoeraUpdateRequest("Zerbitzatua")
                    )
                    if (!res.isSuccessful && firstError == null) {
                        firstError = "Errorea #${e.id} garbitzean (HTTP ${res.code()})"
                    }
                } catch (ex: Exception) {
                    if (firstError == null) {
                        firstError = "Errorea #${e.id} garbitzean: ${ex.localizedMessage ?: "Konexio errorea"}"
                    }
                }
            }
            if (firstError != null) {
                _uiState.update { it.copy(errorea = firstError) }
            }
            kargatuEskaerakSuspend()
        }
    }

    fun berreskuratuEskaera(eskaeraId: Int) {
        markatuEskaeraEginda(eskaeraId, "Prestatua")
    }

    fun ezabatuEskaera(eskaeraId: Int) {
        viewModelScope.launch {
            try {
                val res = RetrofitClient.apiService.ezabatuEskaera(eskaeraId)
                if (res.isSuccessful) {
                    kargatuEskaerakSuspend()
                } else {
                    _uiState.update {
                        it.copy(errorea = "Errorea eskaera ezabatzean (HTTP ${res.code()})")
                    }
                }
            } catch (ex: Exception) {
                _uiState.update { it.copy(errorea = "Errorea eskaera ezabatzean: ${ex.message}") }
            }
        }
    }

    fun aldatuFiltroa(filtroa: String) {
        _uiState.update { it.copy(unekoFiltroa = filtroa) }
    }

    fun aldatuServerUrl(berria: String) {
        if (!RetrofitClient.isValidBaseUrl(berria)) {
            _uiState.update { it.copy(errorea = "API URL baliogabea (http:// edo https:// behar da).") }
            return
        }
        RetrofitClient.serverBaseUrl = berria
        _uiState.update { it.copy(serverUrl = RetrofitClient.serverBaseUrl) }
        kargatuEskaerak()
    }
}
