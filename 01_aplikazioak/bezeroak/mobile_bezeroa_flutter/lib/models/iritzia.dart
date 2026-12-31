class Iritzia {
  final int id;
  final int bezeroaId;
  final String bezeroIzena;
  final String bezeroEmaila;
  final String? tiketZenbakia;
  final bool egiaztatua;
  final int balorazioa; // 0-5 izarrak
  final String? testua;
  final String sortzeData;

  Iritzia({
    required this.id,
    required this.bezeroaId,
    required this.bezeroIzena,
    required this.bezeroEmaila,
    this.tiketZenbakia,
    this.egiaztatua = false,
    required this.balorazioa,
    this.testua,
    required this.sortzeData,
  });

  String get dataLaburra {
    if (sortzeData.isEmpty) return '';
    if (sortzeData.contains('T')) return sortzeData.split('T').first;
    if (sortzeData.contains(' ')) return sortzeData.split(' ').first;
    return sortzeData;
  }

  factory Iritzia.fromJson(Map<String, dynamic> json) {
    final tiket = json['tiketZenbakia'] as String?;
    return Iritzia(
      id: (json['id'] as num?)?.toInt() ?? 0,
      bezeroaId: (json['bezeroaId'] as num?)?.toInt() ?? 0,
      bezeroIzena: json['bezeroIzena'] as String? ?? 'Bezeroa',
      bezeroEmaila: json['bezeroEmaila'] as String? ?? '',
      tiketZenbakia: tiket,
      egiaztatua: (json['egiaztatua'] as bool?) ?? (tiket != null && tiket.trim().isNotEmpty),
      balorazioa: (json['balorazioa'] as num?)?.toInt() ?? 5,
      testua: json['testua'] as String?,
      sortzeData: json['sortzeData'] as String? ?? '',
    );
  }
}

class IritziEstatistikak {
  final int guztiraIritziak;
  final double batazBestekoBalorazioa;
  final int bostIzarrak;
  final int lauIzarrak;
  final int hiruIzarrak;
  final int biIzarrak;
  final int izarBat;
  final int zeroIzar;

  IritziEstatistikak({
    required this.guztiraIritziak,
    required this.batazBestekoBalorazioa,
    required this.bostIzarrak,
    required this.lauIzarrak,
    required this.hiruIzarrak,
    required this.biIzarrak,
    required this.izarBat,
    required this.zeroIzar,
  });

  factory IritziEstatistikak.fromJson(Map<String, dynamic> json) {
    return IritziEstatistikak(
      guztiraIritziak: (json['guztiraIritziak'] as num?)?.toInt() ??
          (json['guztira_iritziak'] as num?)?.toInt() ??
          0,
      batazBestekoBalorazioa: (json['batazBestekoBalorazioa'] as num?)?.toDouble() ??
          (json['bataz_besteko_balorazioa'] as num?)?.toDouble() ??
          0.0,
      bostIzarrak: (json['bostIzarrak'] as num?)?.toInt() ??
          (json['bost_izarrak'] as num?)?.toInt() ??
          0,
      lauIzarrak: (json['lauIzarrak'] as num?)?.toInt() ??
          (json['lau_izarrak'] as num?)?.toInt() ??
          0,
      hiruIzarrak: (json['hiruIzarrak'] as num?)?.toInt() ??
          (json['hiru_izarrak'] as num?)?.toInt() ??
          0,
      biIzarrak: (json['biIzarrak'] as num?)?.toInt() ??
          (json['bi_izarrak'] as num?)?.toInt() ??
          0,
      izarBat: (json['izarBat'] as num?)?.toInt() ??
          (json['izar_bat'] as num?)?.toInt() ??
          0,
      zeroIzar: (json['zeroIzar'] as num?)?.toInt() ??
          (json['zero_izar'] as num?)?.toInt() ??
          0,
    );
  }
}
