import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import '../models/platera.dart';
import '../models/erreserba.dart';
import '../models/iritzia.dart';

class ApiEndpointPreset {
  final String id;
  final String label;
  final String subtitle;
  final String url;

  const ApiEndpointPreset({
    required this.id,
    required this.label,
    required this.subtitle,
    required this.url,
  });
}

class ApiConnectionStatus {
  final bool apiConnected;
  final bool dbConnected;
  final bool autoMode;
  final String activeLabel;
  final String activeUrl;
  final String message;

  const ApiConnectionStatus({
    required this.apiConnected,
    required this.dbConnected,
    required this.autoMode,
    required this.activeLabel,
    required this.activeUrl,
    required this.message,
  });

  bool get isHealthy => apiConnected && dbConnected;
}

class ApiService {
  static const String _prefUrlKey = 'api_base_url_v2';
  static const String _prefAutoKey = 'api_auto_mode_v2';
  static const String _prefBookingsKey = 'my_confirmed_bookings_v1';
  static const String _prefContactKey = 'saved_customer_contact_v1';

  /// Lehentasun-ordena: lehenengo Eskolako DMZ (Tailscale / LAN), eta itzalita badago VM/PC (Tailscale / Wi-Fi / USB).
  static const List<ApiEndpointPreset> presets = [
    ApiEndpointPreset(
      id: 'school_ts',
      label: 'Eskola DMZ (Tailscale)',
      subtitle: '1taldea-dmz · 100.123.223.123:5050',
      url: 'http://100.123.223.123:5050/api/v1',
    ),
    ApiEndpointPreset(
      id: 'school_lan',
      label: 'Eskola DMZ (LAN)',
      subtitle: 'Gelako sarea · 192.168.20.5:5050',
      url: 'http://192.168.20.5:5050/api/v1',
    ),
    ApiEndpointPreset(
      id: 'vm_ts',
      label: 'VM / PC (Tailscale)',
      subtitle: 'ander-sgb5pro · 100.75.27.73:5050',
      url: 'http://100.75.27.73:5050/api/v1',
    ),
    ApiEndpointPreset(
      id: 'vm_lan',
      label: 'VM / PC (Wi-Fi)',
      subtitle: 'Sare lokala · 192.168.1.128:5050',
      url: 'http://192.168.1.128:5050/api/v1',
    ),
    ApiEndpointPreset(
      id: 'local_usb',
      label: 'Lokala / USB ADB',
      subtitle: '127.0.0.1:5050',
      url: 'http://127.0.0.1:5050/api/v1',
    ),
  ];

  static final RegExp _validImageKeyRegex = RegExp(
    r'^platerak/[a-zA-Z0-9_-]+\.(jpg|jpeg|png|webp)$',
  );

  static const Map<String, String> _categoryFallbackMap = {
    'Sarrerakoa': 'sarrerakoa.jpg',
    'Lehena': 'lehena.jpg',
    'Pastak': 'lehena.jpg',
    'Bigarrena': 'bigarrena.jpg',
    'Postrea': 'postrea.jpg',
    'Edaria': 'ardoak.jpg',
    'Urak': 'urak.jpg',
    'Freskagarriak': 'freskagarriak.jpg',
    'Garagardoak': 'garagardoak.jpg',
    'Sagardoak': 'sagardoak.jpg',
    'Ardoak': 'ardoak.jpg',
    'Kafeak': 'kafeak.jpg',
    'Infusioak': 'infusioak.jpg',
    'Likoreak': 'likoreak.jpg',
    'Konbinatuak': 'konbinatuak.jpg',
    'Koktailak': 'koktailak.jpg',
  };

  static String _baseUrl = presets.first.url;
  static bool _autoMode = true;

  static String get baseUrl => _baseUrl;
  static bool get autoMode => _autoMode;

  static final ValueNotifier<ApiConnectionStatus> connectionStatus =
      ValueNotifier<ApiConnectionStatus>(
    ApiConnectionStatus(
      apiConnected: false,
      dbConnected: false,
      autoMode: true,
      activeLabel: presets.first.label,
      activeUrl: presets.first.url,
      message: 'Zerbitzaria bilatzen...',
    ),
  );

  static String labelForUrl(String url) {
    final norm = _normalizeUrl(url);
    for (final p in presets) {
      if (p.url == norm) return p.label;
    }
    return 'Helbide pertsonalizatua';
  }

  static String _normalizeUrl(String url) {
    var clean = url.trim().replaceAll(RegExp(r'/+$'), '');
    if (clean.isEmpty) return presets.first.url;
    if (!clean.startsWith('http://') && !clean.startsWith('https://')) {
      clean = 'http://$clean';
    }
    if (!clean.endsWith('/api/v1')) {
      clean = '$clean/api/v1';
    }
    return clean;
  }

  static String get rootUrl => _baseUrl.replaceAll(RegExp(r'/api/v1/?$'), '');

  static String mediaUrl(String relativePath) {
    final clean = relativePath.replaceFirst(RegExp(r'^/+'), '');
    return '$rootUrl/media/public/$clean';
  }

  static String dishImageUrl(Platera platera) {
    final key = platera.irudiErreferentzia?.trim();
    if (key != null && _validImageKeyRegex.hasMatch(key)) {
      return mediaUrl(key);
    }
    if (platera.id > 0) {
      return mediaUrl('platerak/platera_${platera.id}.jpg');
    }
    return categoryFallbackImageUrl(platera.kategoria);
  }

  static String categoryFallbackImageUrl(String kategoria) {
    final file = _categoryFallbackMap[kategoria] ?? 'bigarrena.jpg';
    return mediaUrl('kategoriak/$file');
  }

  static Map<String, String> get _headers => {
        'Content-Type': 'application/json; charset=utf-8',
        'Accept': 'application/json',
        'X-App-Id': 'android_bezeroak',
        'X-App-Name': 'Android Bezero Aplikazioa',
        'X-Client-Host': 'Android-Bezeroa',
        'X-Client-User': 'bezeroa',
      };

  static Future<void> init() async {
    final prefs = await SharedPreferences.getInstance();
    _autoMode = prefs.getBool(_prefAutoKey) ?? true;
    final savedUrl = prefs.getString(_prefUrlKey);
    if (savedUrl != null && savedUrl.trim().isNotEmpty) {
      _baseUrl = _normalizeUrl(savedUrl);
    }

    if (_autoMode) {
      await autoResolveBestServer();
    } else {
      await checkHealth();
    }
  }

  static Future<void> setAutoMode(bool enabled) async {
    _autoMode = enabled;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setBool(_prefAutoKey, enabled);
    if (enabled) {
      await autoResolveBestServer();
    }
  }

  static Future<void> setBaseUrl(String url, {bool disableAutoMode = true}) async {
    _baseUrl = _normalizeUrl(url);
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_prefUrlKey, _baseUrl);
    if (disableAutoMode) {
      _autoMode = false;
      await prefs.setBool(_prefAutoKey, false);
    }
  }

  /// Eskolako APIa probatzen du lehenik (Tailscale -> LAN); itzalita badago VM/PC APIra igarotzen da automatikoki.
  static Future<(bool, bool, String)> autoResolveBestServer() async {
    (bool, bool, String)? firstReachable;
    String? firstReachableUrl;

    for (final candidate in presets) {
      final res = await _probeHealth(candidate.url, timeout: const Duration(milliseconds: 2200));
      if (res.$1 && res.$2) {
        _baseUrl = candidate.url;
        final prefs = await SharedPreferences.getInstance();
        await prefs.setString(_prefUrlKey, _baseUrl);
        connectionStatus.value = ApiConnectionStatus(
          apiConnected: true,
          dbConnected: true,
          autoMode: _autoMode,
          activeLabel: candidate.label,
          activeUrl: _baseUrl,
          message: '${candidate.label} konektatuta (MySQL aktibo)',
        );
        return (true, true, '${candidate.label} konektatuta.');
      }
      if (res.$1 && firstReachable == null) {
        firstReachable = res;
        firstReachableUrl = candidate.url;
      }
    }

    if (firstReachable != null && firstReachableUrl != null) {
      _baseUrl = firstReachableUrl;
      connectionStatus.value = ApiConnectionStatus(
        apiConnected: true,
        dbConnected: false,
        autoMode: _autoMode,
        activeLabel: labelForUrl(_baseUrl),
        activeUrl: _baseUrl,
        message: firstReachable.$3,
      );
      return firstReachable;
    }

    connectionStatus.value = ApiConnectionStatus(
      apiConnected: false,
      dbConnected: false,
      autoMode: _autoMode,
      activeLabel: 'Lineaz kanpo',
      activeUrl: _baseUrl,
      message: 'Ez da erantzuten duen APIrik aurkitu (Eskola DMZ ezta VM/PC). Egiaztatu Tailscale aktibo dagoela.',
    );
    return (false, false, connectionStatus.value.message);
  }

  static Future<(bool, bool, String)> _probeHealth(
    String apiBaseUrl, {
    Duration timeout = const Duration(seconds: 3),
  }) async {
    try {
      final root = apiBaseUrl.replaceAll(RegExp(r'/api/v1/?$'), '');
      final uri = Uri.parse('$root/health');
      final res = await http.get(uri, headers: _headers).timeout(timeout);
      if (res.statusCode == 200) {
        return (true, true, 'API eta MySQL datu-basea konektatuta daude.');
      }
      if (res.statusCode == 503) {
        return (true, false, 'APIa martxan dago, baina datu-basea deskonektatuta dago.');
      }
      return (false, false, 'API egoera kodea: ${res.statusCode}');
    } catch (_) {
      return (false, false, 'Ezin da APIarekin konektatu ($apiBaseUrl)');
    }
  }

  static Future<(bool, bool, String)> checkHealth() async {
    final res = await _probeHealth(_baseUrl);
    connectionStatus.value = ApiConnectionStatus(
      apiConnected: res.$1,
      dbConnected: res.$2,
      autoMode: _autoMode,
      activeLabel: res.$1 ? labelForUrl(_baseUrl) : 'Lineaz kanpo',
      activeUrl: _baseUrl,
      message: res.$3,
    );
    return res;
  }

  static Future<http.Response> _getWithFallback(
    String subpath, {
    Duration timeout = const Duration(seconds: 5),
  }) async {
    try {
      return await http.get(Uri.parse('$_baseUrl$subpath'), headers: _headers).timeout(timeout);
    } catch (firstErr) {
      if (_autoMode) {
        final (apiOk, _, _) = await autoResolveBestServer();
        if (apiOk) {
          return await http.get(Uri.parse('$_baseUrl$subpath'), headers: _headers).timeout(timeout);
        }
      }
      rethrow;
    }
  }

  static Future<http.Response> _postWithFallback(
    String subpath,
    String body, {
    Duration timeout = const Duration(seconds: 6),
  }) async {
    try {
      return await http
          .post(Uri.parse('$_baseUrl$subpath'), headers: _headers, body: body)
          .timeout(timeout);
    } catch (firstErr) {
      if (_autoMode) {
        final (apiOk, _, _) = await autoResolveBestServer();
        if (apiOk) {
          return await http
              .post(Uri.parse('$_baseUrl$subpath'), headers: _headers, body: body)
              .timeout(timeout);
        }
      }
      rethrow;
    }
  }

  // Platerak lortu
  static Future<List<Platera>> getPlaterak({String? kategoria}) async {
    String subpath = '/platerak';
    if (kategoria != null && kategoria != 'Guztiak' && kategoria.isNotEmpty) {
      subpath += '?kategoria=${Uri.encodeComponent(kategoria)}';
    }
    final res = await _getWithFallback(subpath);
    if (res.statusCode == 200) {
      final json = jsonDecode(utf8.decode(res.bodyBytes));
      final dataList = json['dataList'] as List<dynamic>? ?? [];
      return dataList
          .map((item) => Platera.fromJson(item as Map<String, dynamic>))
          .where((p) => p.aktibo)
          .toList();
    }
    throw Exception('API errorea platerak eskuratzean (HTTP ${res.statusCode})');
  }

  // Plateren stock ahalmena
  static Future<Map<int, int>> getStockAhalmena() async {
    final Map<int, int> mapa = {};
    try {
      final res = await _getWithFallback('/platerak/erabilgarritasuna');
      if (res.statusCode == 200) {
        final json = jsonDecode(utf8.decode(res.bodyBytes));
        final dataList = json['dataList'] as List<dynamic>? ?? [];
        for (final item in dataList) {
          final pId = (item['plateraId'] as num?)?.toInt() ?? 0;
          final kop = (item['eginDaitezkeenPlaterak'] as num?)?.toInt() ?? 0;
          if (pId > 0) mapa[pId] = kop;
        }
      }
    } catch (_) {
      // Stocka aukerakoa da bistaratzeko; ez oztopatu karta
    }
    return mapa;
  }

  // Mahai libreak lortu (data, txanda, pertsonaKopurua eta kokapena)
  static Future<(bool, List<Map<String, dynamic>>, String?)> getMahaiakDisponibleak({
    required String data,
    required String txanda,
    int? pertsonaKopurua,
    String? kokapena,
  }) async {
    try {
      var subpath = '/mahaiak/disponibleak?data=${Uri.encodeComponent(data)}&txanda=${Uri.encodeComponent(txanda)}';
      if (pertsonaKopurua != null && pertsonaKopurua > 0) {
        subpath += '&pertsonaKopurua=$pertsonaKopurua';
      }
      if (kokapena != null && kokapena.isNotEmpty && kokapena != 'Guztiak') {
        subpath += '&kokapena=${Uri.encodeComponent(kokapena)}';
      }
      final res = await _getWithFallback(subpath);
      if (res.statusCode == 200) {
        final json = jsonDecode(utf8.decode(res.bodyBytes));
        final dataList = json['dataList'] as List<dynamic>? ?? [];
        return (true, dataList.map((item) => item as Map<String, dynamic>).toList(), null);
      }
      return (false, <Map<String, dynamic>>[], 'Ezin izan dira mahaiak kontsultatu (HTTP ${res.statusCode}).');
    } catch (_) {
      return (false, <Map<String, dynamic>>[], 'Konexio errorea mahai libreak egiaztatzean.');
    }
  }

  // Erreserba berria sortu (409 Conflict eta balidazioak kontrolatuz)
  static Future<(bool, String, Erreserba?)> sortuErreserba({
    required String data,
    required String txanda,
    required int pertsonaKopurua,
    required String izena,
    required String abizena,
    required String emaila,
    required String telefonoa,
    int? mahaiaId,
    int? mahaiZenbakia,
    String? oharrak,
  }) async {
    try {
      final body = jsonEncode({
        'data': data,
        'txanda': txanda,
        'pertsonaKopurua': pertsonaKopurua,
        'bezeroIzena': izena.trim(),
        'bezeroAbizena': abizena.trim().isEmpty ? '-' : abizena.trim(),
        'bezeroEmaila': emaila.trim().toLowerCase(),
        'bezeroTelefonoa': telefonoa.trim(),
        if (mahaiaId != null && mahaiaId > 0) 'mahaiaId': mahaiaId,
        if (mahaiZenbakia != null && mahaiZenbakia > 0) 'mahaiZenbakia': mahaiZenbakia,
        if (oharrak != null && oharrak.trim().isNotEmpty) 'oharrak': oharrak.trim(),
      });

      final res = await _postWithFallback('/erreserbak', body);
      final json = jsonDecode(utf8.decode(res.bodyBytes)) as Map<String, dynamic>;

      if (res.statusCode == 200 || res.statusCode == 201) {
        final err = json['data'] != null
            ? Erreserba.fromJson(json['data'] as Map<String, dynamic>)
            : null;
        if (err != null) {
          await saveLocalBooking(err);
        }
        await saveCustomerContact(
          izena: izena.trim(),
          abizena: abizena.trim(),
          emaila: emaila.trim(),
          telefonoa: telefonoa.trim(),
        );
        return (true, json['message'] as String? ?? 'Erreserba arrakastaz baieztatu da!', err);
      } else if (res.statusCode == 409) {
        return (
          false,
          json['message'] as String? ??
              'Mahaia jada erreserbatuta dago data eta txanda horretan. Hautatu beste mahai edo txanda bat.',
          null,
        );
      } else {
        return (false, json['message'] as String? ?? 'Errorea erreserba egitean (${res.statusCode}).', null);
      }
    } catch (_) {
      return (
        false,
        'Ezin da zerbitzariarekin konektatu. Egiaztatu Tailscale edo Wi-Fi konexioa.',
        null,
      );
    }
  }

  // Iritziak lortu
  static Future<List<Iritzia>> getIritziak() async {
    final res = await _getWithFallback('/iritziak');
    if (res.statusCode == 200) {
      final json = jsonDecode(utf8.decode(res.bodyBytes));
      final dataList = json['dataList'] as List<dynamic>? ?? [];
      return dataList.map((item) => Iritzia.fromJson(item as Map<String, dynamic>)).toList();
    }
    throw Exception('API errorea iritziak kargatzean (HTTP ${res.statusCode})');
  }

  // Iritzi estatistikak lortu
  static Future<IritziEstatistikak?> getIritziEstatistikak() async {
    try {
      final res = await _getWithFallback('/iritziak/estatistikak');
      if (res.statusCode == 200) {
        final json = jsonDecode(utf8.decode(res.bodyBytes));
        if (json['data'] != null) {
          return IritziEstatistikak.fromJson(json['data'] as Map<String, dynamic>);
        }
      }
    } catch (_) {
      // Kalkulu lokalarekin jarraitu
    }
    return null;
  }

  // Iritzia sortu (tiket-kode bidez egiaztatua)
  static Future<(bool, int, String)> sortuIritzia({
    required String tiketZenbakia,
    required String izena,
    required String emaila,
    required int balorazioa,
    String? testua,
  }) async {
    try {
      final body = jsonEncode({
        'tiketZenbakia': tiketZenbakia.trim().toUpperCase(),
        'bezeroIzena': izena.trim(),
        'bezeroEmaila': emaila.trim().toLowerCase(),
        'balorazioa': balorazioa,
        if (testua != null && testua.trim().isNotEmpty) 'testua': testua.trim(),
      });
      final res = await _postWithFallback('/iritziak', body);
      final json = jsonDecode(utf8.decode(res.bodyBytes)) as Map<String, dynamic>;
      if (res.statusCode == 200 || res.statusCode == 201) {
        await saveCustomerContact(izena: izena.trim(), emaila: emaila.trim());
        return (
          true,
          res.statusCode,
          json['message'] as String? ?? 'Iritzia egiaztatu eta arrakastaz gorde da!',
        );
      }
      return (
        false,
        res.statusCode,
        json['message'] as String? ?? 'Ezin izan da iritzia gorde (HTTP ${res.statusCode}).',
      );
    } catch (_) {
      return (
        false,
        0,
        'Ezin da zerbitzariarekin konektatu. Egiaztatu Tailscale edo Wi-Fi konexioa.',
      );
    }
  }

  // --- Bezeroaren datu lokalak (SharedPreferences) ---

  static Future<void> saveLocalBooking(Erreserba booking) async {
    final prefs = await SharedPreferences.getInstance();
    final current = await getLocalBookings();
    final updated = [booking, ...current.where((b) => b.id != booking.id)].take(10).toList();
    await prefs.setString(
      _prefBookingsKey,
      jsonEncode(updated.map((e) => e.toJson()).toList()),
    );
  }

  static Future<List<Erreserba>> getLocalBookings() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_prefBookingsKey);
    if (raw == null || raw.isEmpty) return [];
    try {
      final list = jsonDecode(raw) as List<dynamic>;
      return list.map((e) => Erreserba.fromJson(e as Map<String, dynamic>)).toList();
    } catch (_) {
      return [];
    }
  }

  static Future<void> saveCustomerContact({
    String? izena,
    String? abizena,
    String? emaila,
    String? telefonoa,
  }) async {
    final prefs = await SharedPreferences.getInstance();
    final existing = await getSavedCustomerContact();
    final merged = {
      'izena': (izena != null && izena.isNotEmpty) ? izena : (existing['izena'] ?? ''),
      'abizena': (abizena != null && abizena.isNotEmpty) ? abizena : (existing['abizena'] ?? ''),
      'emaila': (emaila != null && emaila.isNotEmpty) ? emaila : (existing['emaila'] ?? ''),
      'telefonoa': (telefonoa != null && telefonoa.isNotEmpty) ? telefonoa : (existing['telefonoa'] ?? ''),
    };
    await prefs.setString(_prefContactKey, jsonEncode(merged));
  }

  static Future<Map<String, String>> getSavedCustomerContact() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_prefContactKey);
    if (raw == null || raw.isEmpty) return {};
    try {
      final map = jsonDecode(raw) as Map<String, dynamic>;
      return map.map((k, v) => MapEntry(k, v?.toString() ?? ''));
    } catch (_) {
      return {};
    }
  }
}
