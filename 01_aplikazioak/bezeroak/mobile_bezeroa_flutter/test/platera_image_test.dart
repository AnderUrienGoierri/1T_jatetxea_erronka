import 'package:flutter_test/flutter_test.dart';
import 'package:jatetxea_bezeroa/models/iritzia.dart';
import 'package:jatetxea_bezeroa/models/platera.dart';
import 'package:jatetxea_bezeroa/services/api_service.dart';

void main() {
  group('Platera eta Media URL probak', () {
    test('APIko irudi-erreferentzia eta zenbakiak ondo irakurtzen ditu', () {
      final platera = Platera.fromJson({
        'id': 4,
        'izena': 'Onddo eta Idiazabal Risottoa',
        'kategoria': 'Lehena',
        'prezioa': 15,
        'irudiErreferentzia': 'platerak/platera_4.jpg',
        'aktibo': true,
      });

      expect(platera.irudiErreferentzia, 'platerak/platera_4.jpg');
      expect(platera.prezioa, 15.0);
      expect(platera.agortuta, isFalse);

      final url = ApiService.dishImageUrl(platera);
      expect(url, endsWith('/media/public/platerak/platera_4.jpg'));
    });

    test('irudirik gabeko platerak ID bidezko irudia eta kategoriaren fallback-a ditu', () {
      final platera = Platera.fromJson({
        'id': 50,
        'izena': 'Errioxa Onketa',
        'kategoria': 'Ardoak',
        'prezioa': 3.5,
      });

      expect(platera.irudiErreferentzia, isNull);
      expect(
        ApiService.dishImageUrl(platera),
        endsWith('/media/public/platerak/platera_50.jpg'),
      );
      expect(
        ApiService.categoryFallbackImageUrl(platera.kategoria),
        endsWith('/media/public/kategoriak/ardoak.jpg'),
      );
    });

    test('stockAhalmena 0 denean platera agortuta gisa markatzen da', () {
      final platera = Platera.fromJson({
        'id': 1,
        'izena': 'Porrusalda Bakailuarekin',
        'kategoria': 'Lehena',
        'prezioa': 13.5,
        'stockAhalmena': 0,
      });

      expect(platera.agortuta, isTrue);
    });
  });

  group('Iritzia ereduaren probak', () {
    test('espazio edo T bidezko data-formatuak laburtzen ditu', () {
      final i1 = Iritzia.fromJson({
        'id': 1,
        'bezeroIzena': 'Ander',
        'balorazioa': 5,
        'testua': 'Oso ona!',
        'sortzeData': '2026-12-30 14:22:10',
        'tiketZenbakia': 'TKT-1234',
        'egiaztatua': true,
      });

      final i2 = Iritzia.fromJson({
        'id': 2,
        'bezeroIzena': 'Ane',
        'balorazioa': 4,
        'testua': 'Giro paregabea',
        'sortzeData': '2026-12-31T20:15:00',
      });

      expect(i1.dataLaburra, '2026-12-30');
      expect(i1.egiaztatua, isTrue);
      expect(i2.dataLaburra, '2026-12-31');
    });
  });
}
