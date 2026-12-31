import 'package:flutter/material.dart';
import '../models/iritzia.dart';
import '../services/api_service.dart';
import '../theme/app_theme.dart';
import 'widgets/api_status_chip.dart';

class IritziakScreen extends StatefulWidget {
  const IritziakScreen({super.key});

  @override
  State<IritziakScreen> createState() => _IritziakScreenState();
}

class _IritziakScreenState extends State<IritziakScreen> {
  List<Iritzia> _iritziak = [];
  IritziEstatistikak? _estatistikak;
  bool _kargatzen = true;
  String? _errorea;
  int? _izarIragazkia;

  @override
  void initState() {
    super.initState();
    _kargatuDatuak();
  }

  Future<void> _kargatuDatuak() async {
    setState(() {
      _kargatzen = true;
      _errorea = null;
    });

    try {
      final results = await Future.wait([
        ApiService.getIritziak(),
        ApiService.getIritziEstatistikak(),
      ]);
      if (!mounted) return;
      setState(() {
        _iritziak = results[0] as List<Iritzia>;
        _estatistikak = results[1] as IritziEstatistikak?;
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

  Future<void> _irekiIritziFormularioa() async {
    final saved = await ApiService.getSavedCustomerContact();
    if (!mounted) return;

    int hautatutakoIzarrak = 5;
    final fullSavedName = [saved['izena'] ?? '', saved['abizena'] ?? '']
        .where((s) => s.trim().isNotEmpty && s.trim() != '-')
        .join(' ');
    final izenaController = TextEditingController(text: fullSavedName);
    final emailController = TextEditingController(text: saved['emaila'] ?? '');
    final tiketController = TextEditingController();
    final testuController = TextEditingController();
    final formKey = GlobalKey<FormState>();
    bool bidaltzen = false;
    String? modalError;

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (ctx) => StatefulBuilder(
        builder: (context, setModalState) => Container(
          padding: EdgeInsets.only(
            left: 20,
            right: 20,
            top: 20,
            bottom: MediaQuery.of(context).viewInsets.bottom + 24,
          ),
          decoration: const BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
          ),
          child: SingleChildScrollView(
            child: Form(
              key: formKey,
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Center(
                    child: Container(
                      width: 48,
                      height: 4,
                      decoration: BoxDecoration(
                        color: Colors.grey.shade300,
                        borderRadius: BorderRadius.circular(2),
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),
                  const Text(
                    'Utzi Zure Balorazioa',
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                      color: AppTheme.darkCharcoal,
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    'Iritzi errealak bermatzeko, jatetxeko ordainketa-tiketeko kodea beharrezkoa da.',
                    style: TextStyle(fontSize: 12, color: Colors.grey.shade600),
                  ),
                  const SizedBox(height: 14),

                  if (modalError != null) ...[
                    Container(
                      width: double.infinity,
                      padding: const EdgeInsets.all(10),
                      decoration: BoxDecoration(
                        color: AppTheme.dangerBg,
                        borderRadius: BorderRadius.circular(10),
                        border: Border.all(color: AppTheme.dangerBorder),
                      ),
                      child: Row(
                        children: [
                          const Icon(Icons.error_outline, color: AppTheme.danger, size: 18),
                          const SizedBox(width: 8),
                          Expanded(
                            child: Text(
                              modalError!,
                              style: const TextStyle(
                                fontSize: 12,
                                color: AppTheme.danger,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 12),
                  ],

                  // Izar interaktiboak
                  Center(
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: List.generate(5, (index) {
                        final izarZenb = index + 1;
                        return IconButton(
                          iconSize: 36,
                          padding: const EdgeInsets.symmetric(horizontal: 4),
                          icon: Icon(
                            izarZenb <= hautatutakoIzarrak ? Icons.star_rounded : Icons.star_border_rounded,
                            color: AppTheme.parmigianoGold,
                          ),
                          onPressed: () {
                            setModalState(() => hautatutakoIzarrak = izarZenb);
                          },
                        );
                      }),
                    ),
                  ),
                  Center(
                    child: Text(
                      '$hautatutakoIzarrak / 5 izar',
                      style: const TextStyle(
                        fontWeight: FontWeight.bold,
                        color: AppTheme.chiantiWine,
                      ),
                    ),
                  ),
                  const SizedBox(height: 16),

                  TextFormField(
                    controller: tiketController,
                    textCapitalization: TextCapitalization.characters,
                    decoration: const InputDecoration(
                      labelText: 'Tiket-kodea *',
                      hintText: 'Adib.: TK-20261231-0001',
                      prefixIcon: Icon(Icons.receipt_long_outlined, size: 20),
                      isDense: true,
                    ),
                    validator: (v) =>
                        (v == null || v.trim().isEmpty) ? 'Tiket-kodea beharrezkoa da' : null,
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: izenaController,
                    textCapitalization: TextCapitalization.words,
                    decoration: const InputDecoration(
                      labelText: 'Izena *',
                      hintText: 'Zure izena',
                      prefixIcon: Icon(Icons.person_outline, size: 20),
                      isDense: true,
                    ),
                    validator: (v) =>
                        (v == null || v.trim().isEmpty) ? 'Izena beharrezkoa da' : null,
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: emailController,
                    keyboardType: TextInputType.emailAddress,
                    decoration: const InputDecoration(
                      labelText: 'Emaila *',
                      hintText: 'zure.emaila@adibidea.eus',
                      prefixIcon: Icon(Icons.email_outlined, size: 20),
                      isDense: true,
                    ),
                    validator: (v) =>
                        (v == null || !v.contains('@')) ? 'Email balioduna sartu' : null,
                  ),
                  const SizedBox(height: 10),
                  TextFormField(
                    controller: testuController,
                    maxLines: 3,
                    decoration: const InputDecoration(
                      labelText: 'Iruzkina edo esperientzia (aukerakoa)',
                      hintText: 'Adib.: Txuleta eta zerbitzua bikainak izan dira...',
                      isDense: true,
                    ),
                  ),
                  const SizedBox(height: 18),

                  SizedBox(
                    width: double.infinity,
                    child: ElevatedButton(
                      onPressed: bidaltzen
                          ? null
                          : () async {
                              if (!formKey.currentState!.validate()) return;
                              setModalState(() {
                                bidaltzen = true;
                                modalError = null;
                              });

                              final (ondo, _, mezua) = await ApiService.sortuIritzia(
                                tiketZenbakia: tiketController.text.trim().toUpperCase(),
                                izena: izenaController.text.trim(),
                                emaila: emailController.text.trim(),
                                balorazioa: hautatutakoIzarrak,
                                testua: testuController.text.trim().isNotEmpty
                                    ? testuController.text.trim()
                                    : null,
                              );

                              if (!ctx.mounted) return;
                              setModalState(() => bidaltzen = false);

                              if (ondo) {
                                Navigator.pop(ctx);
                                if (mounted) {
                                  ScaffoldMessenger.of(this.context).showSnackBar(
                                    SnackBar(
                                      backgroundColor: AppTheme.basilGreen,
                                      content: Text(
                                        mezua,
                                        style: const TextStyle(color: Colors.white),
                                      ),
                                    ),
                                  );
                                  _kargatuDatuak();
                                }
                              } else {
                                setModalState(() => modalError = mezua);
                              }
                            },
                      style: ElevatedButton.styleFrom(
                        backgroundColor: AppTheme.chiantiWine,
                        foregroundColor: Colors.white,
                        padding: const EdgeInsets.symmetric(vertical: 14),
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                      ),
                      child: bidaltzen
                          ? const SizedBox(
                              width: 20,
                              height: 20,
                              child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2),
                            )
                          : const Text(
                              'Iritzia Egiaztatu eta Argitaratu',
                              style: TextStyle(fontWeight: FontWeight.bold),
                            ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final iragazitakoak = _izarIragazkia == null
        ? _iritziak
        : _iritziak.where((i) => i.balorazioa == _izarIragazkia).toList();

    return Scaffold(
      backgroundColor: AppTheme.warmBackground,
      appBar: AppBar(
        backgroundColor: AppTheme.chiantiWine,
        elevation: 0,
        title: const Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              'Bezeroen Iritziak',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold, color: Colors.white),
            ),
            Text(
              'T1 Jatetxea · Tiket Bidez Egiaztatutako Balorazioak',
              style: TextStyle(fontSize: 11, color: AppTheme.parmigianoGold),
            ),
          ],
        ),
        actions: [
          ApiStatusChip(onChanged: _kargatuDatuak),
        ],
      ),
      floatingActionButton: FloatingActionButton.extended(
        backgroundColor: AppTheme.chiantiWine,
        icon: const Icon(Icons.rate_review_rounded, color: Colors.white),
        label: const Text(
          'Utzi Iritzia',
          style: TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
        ),
        onPressed: _irekiIritziFormularioa,
      ),
      body: _kargatzen
          ? const Center(child: CircularProgressIndicator(color: AppTheme.chiantiWine))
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
                          'Ezin izan dira iritziak kargatu',
                          style: TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
                        ),
                        const SizedBox(height: 6),
                        Text(
                          _errorea!,
                          textAlign: TextAlign.center,
                          style: TextStyle(fontSize: 12, color: Colors.grey.shade600),
                        ),
                        const SizedBox(height: 16),
                        ElevatedButton.icon(
                          onPressed: _kargatuDatuak,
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
              : RefreshIndicator(
                  color: AppTheme.chiantiWine,
                  onRefresh: _kargatuDatuak,
                  child: ListView(
                    padding: const EdgeInsets.all(16),
                    children: [
                      _buildEstatistikakCard(),
                      const SizedBox(height: 14),

                      // Izar iragazki azkarra
                      SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        child: Row(
                          children: [
                            _starFilterChip(null, 'Guztiak (${_iritziak.length})'),
                            for (int s = 5; s >= 1; s--)
                              _starFilterChip(s, '$s izar'),
                          ],
                        ),
                      ),
                      const SizedBox(height: 14),

                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Text(
                            'Balorazioak (${iragazitakoak.length})',
                            style: const TextStyle(
                              fontSize: 16,
                              fontWeight: FontWeight.bold,
                              color: AppTheme.darkCharcoal,
                            ),
                          ),
                          TextButton.icon(
                            onPressed: _irekiIritziFormularioa,
                            icon: const Icon(Icons.add, size: 16, color: AppTheme.chiantiWine),
                            label: const Text(
                              'Idatzi',
                              style: TextStyle(color: AppTheme.chiantiWine, fontSize: 13),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 6),

                      if (iragazitakoak.isEmpty)
                        Container(
                          padding: const EdgeInsets.all(28),
                          decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(color: Colors.grey.shade200),
                          ),
                          child: Column(
                            children: [
                              Icon(Icons.chat_bubble_outline, size: 44, color: Colors.grey.shade400),
                              const SizedBox(height: 10),
                              Text(
                                _izarIragazkia == null
                                    ? 'Oraindik ez dago iritzirik.'
                                    : 'Ez dago $_izarIragazkia izarreko iritzirik.',
                                style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 15),
                              ),
                              const SizedBox(height: 4),
                              Text(
                                'Izan lehena zure tiket-kodearekin balorazioa uzten!',
                                style: TextStyle(color: Colors.grey.shade600, fontSize: 12),
                              ),
                            ],
                          ),
                        )
                      else
                        ...iragazitakoak.map(_buildIritziCard),

                      const SizedBox(height: 76),
                    ],
                  ),
                ),
    );
  }

  Widget _starFilterChip(int? star, String label) {
    final selected = _izarIragazkia == star;
    return Padding(
      padding: const EdgeInsets.only(right: 6),
      child: ChoiceChip(
        label: Text(label),
        selected: selected,
        selectedColor: AppTheme.chiantiWine,
        backgroundColor: Colors.white,
        showCheckmark: false,
        labelStyle: TextStyle(
          fontSize: 12,
          fontWeight: selected ? FontWeight.bold : FontWeight.w500,
          color: selected ? Colors.white : AppTheme.darkCharcoal,
        ),
        side: BorderSide(color: selected ? AppTheme.chiantiWine : Colors.grey.shade300),
        onSelected: (_) => setState(() => _izarIragazkia = star),
      ),
    );
  }

  Widget _buildEstatistikakCard() {
    final kop5 = _estatistikak?.bostIzarrak ?? _iritziak.where((i) => i.balorazioa == 5).length;
    final kop4 = _estatistikak?.lauIzarrak ?? _iritziak.where((i) => i.balorazioa == 4).length;
    final kop3 = _estatistikak?.hiruIzarrak ?? _iritziak.where((i) => i.balorazioa == 3).length;
    final kop2 = _estatistikak?.biIzarrak ?? _iritziak.where((i) => i.balorazioa == 2).length;
    final kop1 = _estatistikak?.izarBat ?? _iritziak.where((i) => i.balorazioa == 1).length;

    final guztiraKop = kop5 + kop4 + kop3 + kop2 + kop1;
    final guztira = _estatistikak?.guztiraIritziak ?? _iritziak.length;
    final media = (_estatistikak != null && guztira > 0)
        ? _estatistikak!.batazBestekoBalorazioa
        : (guztiraKop > 0
            ? (kop5 * 5.0 + kop4 * 4.0 + kop3 * 3.0 + kop2 * 2.0 + kop1 * 1.0) / guztiraKop
            : 0.0);

    return Card(
      elevation: 1,
      color: Colors.white,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
      child: Padding(
        padding: const EdgeInsets.all(18),
        child: Row(
          children: [
            Column(
              crossAxisAlignment: CrossAxisAlignment.center,
              children: [
                Text(
                  media.toStringAsFixed(1),
                  style: const TextStyle(
                    fontSize: 42,
                    fontWeight: FontWeight.w900,
                    color: AppTheme.chiantiWine,
                  ),
                ),
                Row(
                  mainAxisSize: MainAxisSize.min,
                  children: List.generate(5, (i) {
                    final betea = (i + 1) <= media.round();
                    return Icon(
                      betea ? Icons.star_rounded : Icons.star_border_rounded,
                      size: 16,
                      color: AppTheme.parmigianoGold,
                    );
                  }),
                ),
                const SizedBox(height: 4),
                Text(
                  '$guztira iritzi',
                  style: TextStyle(fontSize: 11, color: Colors.grey.shade600),
                ),
              ],
            ),
            const SizedBox(width: 24),
            Expanded(
              child: Column(
                children: [
                  _buildIzarBarra(5, kop5, guztiraKop),
                  _buildIzarBarra(4, kop4, guztiraKop),
                  _buildIzarBarra(3, kop3, guztiraKop),
                  _buildIzarBarra(2, kop2, guztiraKop),
                  _buildIzarBarra(1, kop1, guztiraKop),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildIzarBarra(int izarra, int kopurua, int guztira) {
    final double portzentaia = guztira > 0 ? (kopurua / guztira) : 0.0;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 2),
      child: Row(
        children: [
          Text('$izarra', style: const TextStyle(fontSize: 11, fontWeight: FontWeight.bold)),
          const SizedBox(width: 4),
          const Icon(Icons.star_rounded, size: 12, color: AppTheme.parmigianoGold),
          const SizedBox(width: 8),
          Expanded(
            child: ClipRRect(
              borderRadius: BorderRadius.circular(4),
              child: LinearProgressIndicator(
                value: portzentaia.clamp(0.0, 1.0),
                backgroundColor: Colors.grey.shade200,
                color: AppTheme.parmigianoGold,
                minHeight: 6,
              ),
            ),
          ),
          const SizedBox(width: 8),
          SizedBox(
            width: 22,
            child: Text(
              '$kopurua',
              textAlign: TextAlign.right,
              style: TextStyle(fontSize: 10, color: Colors.grey.shade600),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildIritziCard(Iritzia iritzia) {
    return Card(
      elevation: 0.5,
      color: Colors.white,
      margin: const EdgeInsets.only(bottom: 10),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: BorderSide(color: Colors.grey.shade200),
      ),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                  radius: 18,
                  backgroundColor: AppTheme.chiantiWine.withValues(alpha: 0.1),
                  child: Text(
                    iritzia.bezeroIzena.isNotEmpty ? iritzia.bezeroIzena[0].toUpperCase() : 'B',
                    style: const TextStyle(
                      color: AppTheme.chiantiWine,
                      fontWeight: FontWeight.bold,
                      fontSize: 14,
                    ),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Flexible(
                            child: Text(
                              iritzia.bezeroIzena,
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13),
                            ),
                          ),
                          if (iritzia.egiaztatua) ...[
                            const SizedBox(width: 6),
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                              decoration: BoxDecoration(
                                color: AppTheme.successBg,
                                borderRadius: BorderRadius.circular(6),
                              ),
                              child: const Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  Icon(Icons.verified_rounded, size: 11, color: AppTheme.basilGreen),
                                  SizedBox(width: 3),
                                  Text(
                                    'Egiaztatua',
                                    style: TextStyle(
                                      fontSize: 9.5,
                                      fontWeight: FontWeight.bold,
                                      color: AppTheme.basilGreen,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ],
                        ],
                      ),
                      if (iritzia.dataLaburra.isNotEmpty)
                        Text(
                          iritzia.dataLaburra,
                          style: TextStyle(fontSize: 11, color: Colors.grey.shade500),
                        ),
                    ],
                  ),
                ),
                Row(
                  children: List.generate(5, (index) {
                    return Icon(
                      index < iritzia.balorazioa ? Icons.star_rounded : Icons.star_border_rounded,
                      size: 16,
                      color: AppTheme.parmigianoGold,
                    );
                  }),
                ),
              ],
            ),
            if (iritzia.testua != null && iritzia.testua!.isNotEmpty) ...[
              const SizedBox(height: 10),
              Text(
                iritzia.testua!,
                style: TextStyle(
                  fontSize: 13.5,
                  color: Colors.grey.shade800,
                  height: 1.4,
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
