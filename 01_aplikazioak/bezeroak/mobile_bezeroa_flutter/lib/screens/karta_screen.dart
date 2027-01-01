import 'package:flutter/material.dart';
import '../models/platera.dart';
import '../services/api_service.dart';
import '../theme/app_theme.dart';
import 'widgets/api_status_chip.dart';

class KartaScreen extends StatefulWidget {
  const KartaScreen({super.key});

  @override
  State<KartaScreen> createState() => _KartaScreenState();
}

class _KartaScreenState extends State<KartaScreen> {
  static const List<(String key, String label)> _mainCategories = [
    ('Guztiak', 'Guztiak'),
    ('Sarrerakoa', 'Sarrerakoak'),
    ('Lehena', 'Lehen Platerak'),
    ('Pastak', 'Pastak'),
    ('Bigarrena', 'Bigarren Platerak'),
    ('Postrea', 'Postreak'),
    ('Edaria', 'Edariak'),
  ];

  static const List<String> _drinkSubcategories = [
    'Urak',
    'Freskagarriak',
    'Garagardoak',
    'Sagardoak',
    'Ardoak',
    'Kafeak',
    'Infusioak',
    'Likoreak',
    'Konbinatuak',
    'Koktailak',
  ];

  static const Map<String, int> _categoryOrder = {
    'Sarrerakoa': 1,
    'Lehena': 2,
    'Pastak': 3,
    'Bigarrena': 4,
    'Postrea': 5,
    'Edaria': 6,
    'Urak': 7,
    'Freskagarriak': 8,
    'Garagardoak': 9,
    'Sagardoak': 10,
    'Ardoak': 11,
    'Kafeak': 12,
    'Infusioak': 13,
    'Likoreak': 14,
    'Konbinatuak': 15,
    'Koktailak': 16,
  };

  List<Platera> _platerGuztiak = [];
  List<Platera> _iragazitakoPlaterak = [];
  bool _kargatzen = true;
  String? _errorea;

  String _hautatutakoKategoria = 'Guztiak';
  String _hautatutakoEdariAzpikat = 'Guztiak';
  final TextEditingController _bilaketaController = TextEditingController();

  @override
  void initState() {
    super.initState();
    _kargatuKarta();
    _bilaketaController.addListener(_iragazi);
  }

  @override
  void dispose() {
    _bilaketaController.dispose();
    super.dispose();
  }

  Future<void> _kargatuKarta() async {
    setState(() {
      _kargatzen = true;
      _errorea = null;
    });

    try {
      final results = await Future.wait([
        ApiService.getPlaterak(),
        ApiService.getStockAhalmena(),
      ]);
      final platerak = results[0] as List<Platera>;
      final stockMapa = results[1] as Map<int, int>;

      for (final p in platerak) {
        if (stockMapa.containsKey(p.id)) {
          p.stockAhalmena = stockMapa[p.id];
        }
      }

      platerak.sort((a, b) {
        final oa = _categoryOrder[a.kategoria] ?? 99;
        final ob = _categoryOrder[b.kategoria] ?? 99;
        if (oa != ob) return oa.compareTo(ob);
        return a.izena.toLowerCase().compareTo(b.izena.toLowerCase());
      });

      if (!mounted) return;
      setState(() {
        _platerGuztiak = platerak;
        _iragazi();
        _kargatzen = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _errorea = e.toString().replaceFirst('Exception: ', '');
        _kargatzen = false;
      });
    }
  }

  bool _daEdaria(String kategoria) {
    return kategoria == 'Edaria' || _drinkSubcategories.contains(kategoria);
  }

  List<String> _daudenEdariAzpikategoriak() {
    final present = _platerGuztiak
        .map((p) => p.kategoria)
        .where((k) => _drinkSubcategories.contains(k))
        .toSet();
    return ['Guztiak', ..._drinkSubcategories.where(present.contains)];
  }

  void _iragazi() {
    final query = _bilaketaController.text.trim().toLowerCase();
    setState(() {
      _iragazitakoPlaterak = _platerGuztiak.where((platera) {
        bool kategoriaBat;
        if (_hautatutakoKategoria == 'Guztiak') {
          kategoriaBat = true;
        } else if (_hautatutakoKategoria == 'Edaria') {
          if (_hautatutakoEdariAzpikat == 'Guztiak') {
            kategoriaBat = _daEdaria(platera.kategoria);
          } else {
            kategoriaBat = platera.kategoria == _hautatutakoEdariAzpikat;
          }
        } else {
          kategoriaBat = platera.kategoria == _hautatutakoKategoria;
        }

        final testuBat = query.isEmpty ||
            platera.izena.toLowerCase().contains(query) ||
            (platera.deskribapena?.toLowerCase().contains(query) ?? false) ||
            platera.kategoria.toLowerCase().contains(query) ||
            (platera.alergenoak?.toLowerCase().contains(query) ?? false);
        return kategoriaBat && testuBat;
      }).toList();
    });
  }

  String _formatPrezioa(double prezioa) {
    return '${prezioa.toStringAsFixed(2).replaceAll('.', ',')} €';
  }

  Widget _buildDishNetworkImage(Platera platera, {double? width, double? height}) {
    final primaryUrl = ApiService.dishImageUrl(platera);
    final fallbackUrl = ApiService.categoryFallbackImageUrl(platera.kategoria);

    return Image.network(
      primaryUrl,
      width: width,
      height: height,
      fit: BoxFit.cover,
      errorBuilder: (context, error, stackTrace) {
        if (primaryUrl == fallbackUrl) {
          return _buildPlaceholderBox(width: width, height: height);
        }
        return Image.network(
          fallbackUrl,
          width: width,
          height: height,
          fit: BoxFit.cover,
          errorBuilder: (_, _, _) => _buildPlaceholderBox(width: width, height: height),
        );
      },
      loadingBuilder: (context, child, loadingProgress) {
        if (loadingProgress == null) return child;
        return Container(
          width: width,
          height: height,
          color: AppTheme.warmBackground,
          child: const Center(
            child: SizedBox(
              width: 20,
              height: 20,
              child: CircularProgressIndicator(
                strokeWidth: 2,
                color: AppTheme.chiantiWine,
              ),
            ),
          ),
        );
      },
    );
  }

  Widget _buildPlaceholderBox({double? width, double? height}) {
    return Container(
      width: width,
      height: height,
      color: AppTheme.warmBackground,
      child: Icon(Icons.restaurant_rounded, color: AppTheme.chiantiWine.withValues(alpha: 0.4), size: 32),
    );
  }

  void _erakutsiPlateraXehetasunak(Platera platera) {
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (ctx) => Container(
        constraints: BoxConstraints(
          maxHeight: MediaQuery.of(ctx).size.height * 0.82,
        ),
        decoration: const BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
        ),
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Stack(
                children: [
                  ClipRRect(
                    borderRadius: const BorderRadius.vertical(top: Radius.circular(24)),
                    child: SizedBox(
                      width: double.infinity,
                      height: 220,
                      child: _buildDishNetworkImage(platera, width: double.infinity, height: 220),
                    ),
                  ),
                  Positioned(
                    top: 12,
                    right: 12,
                    child: Material(
                      color: Colors.black54,
                      shape: const CircleBorder(),
                      child: IconButton(
                        icon: const Icon(Icons.close, color: Colors.white, size: 20),
                        onPressed: () => Navigator.pop(ctx),
                      ),
                    ),
                  ),
                  if (platera.agortuta)
                    Positioned(
                      bottom: 12,
                      left: 16,
                      child: Container(
                        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                        decoration: BoxDecoration(
                          color: AppTheme.danger,
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: const Text(
                          'AGORTUTA GAUR',
                          style: TextStyle(
                            color: Colors.white,
                            fontSize: 11,
                            fontWeight: FontWeight.w800,
                            letterSpacing: 0.6,
                          ),
                        ),
                      ),
                    ),
                ],
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(20, 18, 20, 28),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                                decoration: BoxDecoration(
                                  color: AppTheme.getKategoriaBg(platera.kategoria),
                                  borderRadius: BorderRadius.circular(6),
                                ),
                                child: Text(
                                  platera.kategoria.toUpperCase(),
                                  style: TextStyle(
                                    fontSize: 11,
                                    fontWeight: FontWeight.bold,
                                    color: AppTheme.getKategoriaText(platera.kategoria),
                                  ),
                                ),
                              ),
                              const SizedBox(height: 8),
                              Text(
                                platera.izena,
                                style: const TextStyle(
                                  fontSize: 21,
                                  fontWeight: FontWeight.w800,
                                  color: AppTheme.darkCharcoal,
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 12),
                        Text(
                          _formatPrezioa(platera.prezioa),
                          style: const TextStyle(
                            fontSize: 22,
                            fontWeight: FontWeight.w900,
                            color: AppTheme.chiantiWine,
                          ),
                        ),
                      ],
                    ),
                    if (platera.deskribapena != null && platera.deskribapena!.isNotEmpty) ...[
                      const SizedBox(height: 14),
                      Text(
                        platera.deskribapena!,
                        style: TextStyle(
                          fontSize: 15,
                          color: Colors.grey.shade800,
                          height: 1.5,
                        ),
                      ),
                    ],
                    const SizedBox(height: 16),
                    Wrap(
                      spacing: 10,
                      runSpacing: 8,
                      children: [
                        _detailBadge(
                          icon: platera.agortuta ? Icons.cancel_outlined : Icons.check_circle_outline,
                          text: platera.agortuta ? 'Agortuta' : 'Eskuragarri jatetxean',
                          bg: platera.agortuta ? AppTheme.dangerBg : AppTheme.successBg,
                          fg: platera.agortuta ? AppTheme.danger : AppTheme.basilGreen,
                        ),
                        _detailBadge(
                          icon: Icons.schedule_rounded,
                          text: '~${platera.prestatzeDenboraMin} min',
                          bg: const Color(0xFFF1F5F9),
                          fg: AppTheme.textMain,
                        ),
                      ],
                    ),
                    if (platera.alergenoak != null && platera.alergenoak!.isNotEmpty) ...[
                      const SizedBox(height: 16),
                      Container(
                        width: double.infinity,
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: AppTheme.warningBg,
                          borderRadius: BorderRadius.circular(10),
                          border: Border.all(color: AppTheme.warningBorder),
                        ),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            const Icon(Icons.warning_amber_rounded, color: AppTheme.terracotta, size: 20),
                            const SizedBox(width: 10),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text(
                                    'Alergenoen informazioa',
                                    style: TextStyle(
                                      fontSize: 12,
                                      fontWeight: FontWeight.bold,
                                      color: AppTheme.warningText,
                                    ),
                                  ),
                                  const SizedBox(height: 2),
                                  Text(
                                    platera.alergenoak!,
                                    style: const TextStyle(
                                      fontSize: 13,
                                      color: AppTheme.darkCharcoal,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _detailBadge({
    required IconData icon,
    required String text,
    required Color bg,
    required Color fg,
  }) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
      decoration: BoxDecoration(
        color: bg,
        borderRadius: BorderRadius.circular(8),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 15, color: fg),
          const SizedBox(width: 6),
          Text(
            text,
            style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: fg),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final edariAzpikategoriak = _daudenEdariAzpikategoriak();

    return Scaffold(
      backgroundColor: AppTheme.warmBackground,
      appBar: AppBar(
        backgroundColor: AppTheme.chiantiWine,
        elevation: 0,
        title: const Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              'T1 JATETXEA',
              style: TextStyle(
                fontSize: 17,
                fontWeight: FontWeight.w800,
                letterSpacing: 1.2,
                color: Colors.white,
              ),
            ),
            Text(
              'Osteria & Parrilla · Karta Digitala',
              style: TextStyle(
                fontSize: 11,
                color: AppTheme.parmigianoGold,
                letterSpacing: 0.4,
              ),
            ),
          ],
        ),
        actions: [
          ApiStatusChip(onChanged: _kargatuKarta),
        ],
      ),
      body: Column(
        children: [
          // Bilaketa barra
          Container(
            color: AppTheme.chiantiWine,
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 14),
            child: TextField(
              controller: _bilaketaController,
              style: const TextStyle(color: Colors.white, fontSize: 14),
              decoration: InputDecoration(
                hintText: 'Bilatu platera, edaria edo alergenoak...',
                hintStyle: TextStyle(color: Colors.white.withValues(alpha: 0.65), fontSize: 13),
                prefixIcon: const Icon(Icons.search, color: AppTheme.parmigianoGold, size: 20),
                suffixIcon: _bilaketaController.text.isNotEmpty
                    ? IconButton(
                        icon: const Icon(Icons.clear, color: Colors.white70, size: 18),
                        onPressed: () => _bilaketaController.clear(),
                      )
                    : null,
                filled: true,
                fillColor: Colors.white.withValues(alpha: 0.14),
                contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(12),
                  borderSide: BorderSide.none,
                ),
              ),
            ),
          ),

          // Kategoria nagusiak (datu-baseko benetako kategoriak)
          Container(
            height: 50,
            color: Colors.white,
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
              itemCount: _mainCategories.length,
              separatorBuilder: (_, _) => const SizedBox(width: 8),
              itemBuilder: (context, index) {
                final (key, label) = _mainCategories[index];
                final hautatua = _hautatutakoKategoria == key;
                return ChoiceChip(
                  label: Text(label),
                  selected: hautatua,
                  onSelected: (val) {
                    if (val) {
                      setState(() {
                        _hautatutakoKategoria = key;
                        if (key != 'Edaria') {
                          _hautatutakoEdariAzpikat = 'Guztiak';
                        }
                        _iragazi();
                      });
                    }
                  },
                  selectedColor: AppTheme.chiantiWine,
                  labelStyle: TextStyle(
                    fontSize: 12,
                    fontWeight: hautatua ? FontWeight.bold : FontWeight.w500,
                    color: hautatua ? Colors.white : AppTheme.darkCharcoal,
                  ),
                  backgroundColor: AppTheme.warmBackground,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(18),
                    side: BorderSide(
                      color: hautatua ? AppTheme.chiantiWine : Colors.grey.shade300,
                    ),
                  ),
                  showCheckmark: false,
                );
              },
            ),
          ),

          // Edarien azpikategoriak (Edariak hautatuta dagoenean)
          if (_hautatutakoKategoria == 'Edaria' && edariAzpikategoriak.length > 1)
            Container(
              height: 44,
              color: const Color(0xFFFAF5EE),
              child: ListView.separated(
                scrollDirection: Axis.horizontal,
                padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
                itemCount: edariAzpikategoriak.length,
                separatorBuilder: (_, _) => const SizedBox(width: 6),
                itemBuilder: (context, index) {
                  final sub = edariAzpikategoriak[index];
                  final hautatua = _hautatutakoEdariAzpikat == sub;
                  return ChoiceChip(
                    label: Text(sub == 'Guztiak' ? 'Edari Guztiak' : sub),
                    selected: hautatua,
                    onSelected: (val) {
                      if (val) {
                        setState(() {
                          _hautatutakoEdariAzpikat = sub;
                          _iragazi();
                        });
                      }
                    },
                    selectedColor: AppTheme.goldDark,
                    labelStyle: TextStyle(
                      fontSize: 11,
                      fontWeight: hautatua ? FontWeight.bold : FontWeight.w500,
                      color: hautatua ? Colors.white : AppTheme.darkCharcoal,
                    ),
                    backgroundColor: Colors.white,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(14),
                      side: BorderSide(
                        color: hautatua ? AppTheme.goldDark : Colors.grey.shade300,
                      ),
                    ),
                    showCheckmark: false,
                  );
                },
              ),
            ),

          // Plateren zerrenda
          Expanded(
            child: _kargatzen
                ? const Center(
                    child: CircularProgressIndicator(color: AppTheme.chiantiWine),
                  )
                : _errorea != null
                    ? Center(
                        child: Padding(
                          padding: const EdgeInsets.all(24),
                          child: Column(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(Icons.wifi_off_rounded, size: 48, color: AppTheme.terracotta),
                              const SizedBox(height: 12),
                              const Text(
                                'Ezin izan da karta kargatu',
                                style: TextStyle(
                                  fontSize: 16,
                                  fontWeight: FontWeight.bold,
                                  color: AppTheme.darkCharcoal,
                                ),
                              ),
                              const SizedBox(height: 6),
                              Text(
                                _errorea!,
                                textAlign: TextAlign.center,
                                style: TextStyle(fontSize: 12, color: Colors.grey.shade600),
                              ),
                              const SizedBox(height: 16),
                              ElevatedButton.icon(
                                onPressed: _kargatuKarta,
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: AppTheme.chiantiWine,
                                  foregroundColor: Colors.white,
                                ),
                                icon: const Icon(Icons.refresh, size: 18),
                                label: const Text('Saiatu berriro'),
                              ),
                            ],
                          ),
                        ),
                      )
                    : _iragazitakoPlaterak.isEmpty
                        ? Center(
                            child: Column(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                Icon(Icons.restaurant_menu, size: 48, color: Colors.grey.shade400),
                                const SizedBox(height: 12),
                                Text(
                                  'Ez da platerik aurkitu iragazki honekin',
                                  style: TextStyle(fontSize: 14, color: Colors.grey.shade600),
                                ),
                              ],
                            ),
                          )
                        : RefreshIndicator(
                            color: AppTheme.chiantiWine,
                            onRefresh: _kargatuKarta,
                            child: ListView.separated(
                              padding: const EdgeInsets.fromLTRB(16, 14, 16, 24),
                              itemCount: _iragazitakoPlaterak.length + 1,
                              separatorBuilder: (_, _) => const SizedBox(height: 10),
                              itemBuilder: (context, index) {
                                if (index == 0) {
                                  return Row(
                                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                                    children: [
                                      Text(
                                        '${_iragazitakoPlaterak.length} aukera ikusgai',
                                        style: TextStyle(
                                          fontSize: 12,
                                          fontWeight: FontWeight.w600,
                                          color: Colors.grey.shade600,
                                        ),
                                      ),
                                      Text(
                                        'Sakatu xehetasunak ikusteko',
                                        style: TextStyle(
                                          fontSize: 11,
                                          color: Colors.grey.shade500,
                                        ),
                                      ),
                                    ],
                                  );
                                }
                                final platera = _iragazitakoPlaterak[index - 1];
                                return _buildPlaterCard(platera);
                              },
                            ),
                          ),
          ),
        ],
      ),
    );
  }

  Widget _buildPlaterCard(Platera platera) {
    final agortua = platera.agortuta;

    return Card(
      elevation: 1,
      color: Colors.white,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(color: Colors.grey.shade200),
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: () => _erakutsiPlateraXehetasunak(platera),
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Stack(
                children: [
                  ClipRRect(
                    borderRadius: BorderRadius.circular(10),
                    child: ColorFiltered(
                      colorFilter: agortua
                          ? const ColorFilter.mode(Colors.grey, BlendMode.saturation)
                          : const ColorFilter.mode(Colors.transparent, BlendMode.multiply),
                      child: _buildDishNetworkImage(platera, width: 84, height: 84),
                    ),
                  ),
                  if (agortua)
                    Positioned.fill(
                      child: Container(
                        decoration: BoxDecoration(
                          color: Colors.black.withValues(alpha: 0.45),
                          borderRadius: BorderRadius.circular(10),
                        ),
                        alignment: Alignment.center,
                        child: const Text(
                          'AGORTUTA',
                          style: TextStyle(
                            color: Colors.white,
                            fontSize: 10,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ),
                    ),
                ],
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(
                          child: Wrap(
                            spacing: 6,
                            runSpacing: 4,
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                                decoration: BoxDecoration(
                                  color: AppTheme.getKategoriaBg(platera.kategoria),
                                  borderRadius: BorderRadius.circular(5),
                                ),
                                child: Text(
                                  platera.kategoria,
                                  style: TextStyle(
                                    fontSize: 10,
                                    fontWeight: FontWeight.w700,
                                    color: AppTheme.getKategoriaText(platera.kategoria),
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 8),
                        Text(
                          _formatPrezioa(platera.prezioa),
                          style: TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.w800,
                            color: agortua ? Colors.grey : AppTheme.chiantiWine,
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 5),
                    Text(
                      platera.izena,
                      style: TextStyle(
                        fontSize: 15,
                        fontWeight: FontWeight.bold,
                        color: agortua ? Colors.grey : AppTheme.darkCharcoal,
                      ),
                    ),
                    if (platera.deskribapena != null && platera.deskribapena!.isNotEmpty) ...[
                      const SizedBox(height: 3),
                      Text(
                        platera.deskribapena!,
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                        style: TextStyle(
                          fontSize: 12,
                          color: Colors.grey.shade600,
                          height: 1.3,
                        ),
                      ),
                    ],
                    if (platera.alergenoak != null && platera.alergenoak!.isNotEmpty) ...[
                      const SizedBox(height: 6),
                      Row(
                        children: [
                          const Icon(Icons.warning_amber_rounded, size: 13, color: AppTheme.terracotta),
                          const SizedBox(width: 4),
                          Expanded(
                            child: Text(
                              platera.alergenoak!,
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                fontSize: 11,
                                color: AppTheme.terracotta,
                                fontWeight: FontWeight.w500,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
