import 'package:flutter/material.dart';
import '../models/erreserba.dart';
import '../services/api_service.dart';
import '../theme/app_theme.dart';
import 'widgets/api_status_chip.dart';

class ErreserbakScreen extends StatefulWidget {
  const ErreserbakScreen({super.key});

  @override
  State<ErreserbakScreen> createState() => _ErreserbakScreenState();
}

class _ErreserbakScreenState extends State<ErreserbakScreen> {
  final _formKey = GlobalKey<FormState>();

  static DateTime _hasierakoData() {
    var d = DateTime.now().add(const Duration(days: 1));
    if (d.weekday == DateTime.monday) {
      d = d.add(const Duration(days: 1));
    }
    return d;
  }

  late DateTime _hautatutakoData;
  String _hautatutakoTxanda = 'Bazkaria_1';
  int _pertsonaKopurua = 2;
  String _hautatutakoKokapena = 'Guztiak';

  final List<String> _kokapenak = const [
    'Guztiak',
    'Jantoki Nagusia',
    'Terraza',
    'Barra',
    'VIP',
  ];

  List<Map<String, dynamic>> _mahaiak = [];
  List<Erreserba> _nireErreserbak = [];
  int? _hautatutakoMahaiaId;
  int? _hautatutakoMahaiZenbakia;
  bool _kargatzenMahaiak = false;
  String? _mahaiakErrorea;

  final TextEditingController _izenaController = TextEditingController();
  final TextEditingController _abizenaController = TextEditingController();
  final TextEditingController _emailController = TextEditingController();
  final TextEditingController _telefonoaController = TextEditingController();
  final TextEditingController _oharrakController = TextEditingController();

  bool _bidaltzen = false;
  String? _arrakastaMezua;
  String? _erroreMezua;

  final Map<String, String> _txandak = const {
    'Bazkaria_1': 'Bazkaria 1. txanda (13:30 - 15:00)',
    'Bazkaria_2': 'Bazkaria 2. txanda (15:00 - 16:30)',
    'Afaria_1': 'Afaria 1. txanda (20:30 - 22:00)',
    'Afaria_2': 'Afaria 2. txanda (22:00 - 23:30)',
  };

  @override
  void initState() {
    super.initState();
    _hautatutakoData = _hasierakoData();
    _hasieratuDatuak();
  }

  Future<void> _hasieratuDatuak() async {
    final contact = await ApiService.getSavedCustomerContact();
    final bookings = await ApiService.getLocalBookings();
    if (mounted) {
      setState(() {
        if ((contact['izena'] ?? '').isNotEmpty) _izenaController.text = contact['izena']!;
        if ((contact['abizena'] ?? '').isNotEmpty) _abizenaController.text = contact['abizena']!;
        if ((contact['emaila'] ?? '').isNotEmpty) _emailController.text = contact['emaila']!;
        if ((contact['telefonoa'] ?? '').isNotEmpty) _telefonoaController.text = contact['telefonoa']!;
        _nireErreserbak = bookings;
      });
    }
    await _kargatuMahaiak();
  }

  @override
  void dispose() {
    _izenaController.dispose();
    _abizenaController.dispose();
    _emailController.dispose();
    _telefonoaController.dispose();
    _oharrakController.dispose();
    super.dispose();
  }

  Future<void> _kargatuMahaiak() async {
    setState(() {
      _kargatzenMahaiak = true;
      _mahaiakErrorea = null;
    });
    final (ok, mahaiak, err) = await ApiService.getMahaiakDisponibleak(
      data: _formatData(_hautatutakoData),
      txanda: _hautatutakoTxanda,
      pertsonaKopurua: _pertsonaKopurua,
      kokapena: _hautatutakoKokapena,
    );
    if (!mounted) return;
    setState(() {
      _mahaiak = mahaiak.where((m) => (m['zenbakia'] as num?)?.toInt() != 99).toList();
      _mahaiakErrorea = ok ? null : err;
      _kargatzenMahaiak = false;
      if (_hautatutakoMahaiaId != null &&
          !_mahaiak.any((m) => (m['id'] as num?)?.toInt() == _hautatutakoMahaiaId)) {
        _hautatutakoMahaiaId = null;
        _hautatutakoMahaiZenbakia = null;
      }
    });
  }

  Future<void> _aukeratuData() async {
    DateTime initial = _hautatutakoData;
    if (initial.weekday == DateTime.monday) {
      initial = initial.add(const Duration(days: 1));
    }

    final aukera = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime.now(),
      lastDate: DateTime.now().add(const Duration(days: 90)),
      selectableDayPredicate: (DateTime day) => day.weekday != DateTime.monday,
      helpText: 'HAUTATU ERRESERBA EGUNA (Astelehenetan itxita)',
      builder: (context, child) {
        return Theme(
          data: Theme.of(context).copyWith(
            colorScheme: const ColorScheme.light(
              primary: AppTheme.chiantiWine,
              onPrimary: Colors.white,
              surface: Colors.white,
              onSurface: AppTheme.darkCharcoal,
            ),
          ),
          child: child!,
        );
      },
    );

    if (aukera != null) {
      setState(() {
        _hautatutakoData = aukera;
        _hautatutakoMahaiaId = null;
        _hautatutakoMahaiZenbakia = null;
      });
      _kargatuMahaiak();
    }
  }

  String _formatData(DateTime data) {
    final y = data.year.toString().padLeft(4, '0');
    final m = data.month.toString().padLeft(2, '0');
    final d = data.day.toString().padLeft(2, '0');
    return '$y-$m-$d';
  }

  Future<void> _bidaliErreserba() async {
    if (!_formKey.currentState!.validate()) return;

    if (_hautatutakoData.weekday == DateTime.monday) {
      setState(() {
        _erroreMezua =
            'Astelehenetan jatetxea itxita dago (atseden eguna). Mesedez, aukeratu beste egun bat.';
      });
      return;
    }

    if (_mahaiakErrorea == null && _mahaiak.isEmpty) {
      setState(() {
        _erroreMezua =
            'Ez dago mahai librerik hautatutako data, txanda eta pertsona kopururako. Probatu beste txanda edo eremu bat.';
      });
      return;
    }

    setState(() {
      _bidaltzen = true;
      _arrakastaMezua = null;
      _erroreMezua = null;
    });

    String? oharrak =
        _oharrakController.text.trim().isNotEmpty ? _oharrakController.text.trim() : null;
    if (_hautatutakoKokapena != 'Guztiak' && _hautatutakoMahaiaId == null) {
      final tag = '[Kokapena: $_hautatutakoKokapena]';
      oharrak = oharrak != null ? '$tag $oharrak' : tag;
    }

    final (ondo, mezua, erreserba) = await ApiService.sortuErreserba(
      data: _formatData(_hautatutakoData),
      txanda: _hautatutakoTxanda,
      pertsonaKopurua: _pertsonaKopurua,
      izena: _izenaController.text.trim(),
      abizena: _abizenaController.text.trim(),
      emaila: _emailController.text.trim(),
      telefonoa: _telefonoaController.text.trim(),
      mahaiaId: _hautatutakoMahaiaId,
      mahaiZenbakia: _hautatutakoMahaiZenbakia,
      oharrak: oharrak,
    );

    final updatedBookings = await ApiService.getLocalBookings();
    if (!mounted) return;

    setState(() {
      _bidaltzen = false;
      _nireErreserbak = updatedBookings;
      if (ondo) {
        _arrakastaMezua = mezua;
        _erakutsiBaieztapenModala(erreserba);
      } else {
        _erroreMezua = mezua;
      }
    });

    if (ondo) {
      _kargatuMahaiak();
    }
  }

  void _erakutsiBaieztapenModala(Erreserba? erreserba) {
    final mahaiZenb = erreserba?.mahaiZenbakia ?? _hautatutakoMahaiZenbakia;
    final kok = (erreserba?.kokapena.isNotEmpty ?? false)
        ? erreserba!.kokapena
        : (_hautatutakoKokapena == 'Guztiak' ? 'Jatetxeak esleitua' : _hautatutakoKokapena);

    showDialog<void>(
      context: context,
      barrierDismissible: false,
      builder: (ctx) => AlertDialog(
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        title: const Row(
          children: [
            Icon(Icons.check_circle_rounded, color: AppTheme.basilGreen, size: 28),
            SizedBox(width: 10),
            Expanded(
              child: Text(
                'Erreserba Baieztatuta!',
                style: TextStyle(
                  fontSize: 18,
                  fontWeight: FontWeight.bold,
                  color: AppTheme.darkCharcoal,
                ),
              ),
            ),
          ],
        ),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              padding: const EdgeInsets.all(14),
              decoration: BoxDecoration(
                color: AppTheme.warmBackground,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: AppTheme.parmigianoGold.withValues(alpha: 0.6)),
              ),
              child: Column(
                children: [
                  if (erreserba != null && erreserba.id > 0)
                    _infoErreserbaLerroa('Erreserba kodea', '#${erreserba.id}'),
                  _infoErreserbaLerroa(
                    'Bezeroa',
                    '${_izenaController.text.trim()} ${_abizenaController.text.trim()}',
                  ),
                  _infoErreserbaLerroa('Data', _formatData(_hautatutakoData)),
                  _infoErreserbaLerroa('Txanda', _txandak[_hautatutakoTxanda] ?? _hautatutakoTxanda),
                  _infoErreserbaLerroa('Mahaikideak', '$_pertsonaKopurua pertsona'),
                  if (mahaiZenb != null && mahaiZenb > 0)
                    _infoErreserbaLerroa('Mahaia', 'Mahaia #$mahaiZenb ($kok)'),
                ],
              ),
            ),
            const SizedBox(height: 12),
            Text(
              'Zure erreserba sisteman erregistratu da eta "Nire Erreserbak" atalean gorde dugu.',
              style: TextStyle(fontSize: 12, color: Colors.grey.shade700),
            ),
          ],
        ),
        actions: [
          ElevatedButton(
            onPressed: () {
              Navigator.pop(ctx);
              _oharrakController.clear();
            },
            style: ElevatedButton.styleFrom(
              backgroundColor: AppTheme.chiantiWine,
              foregroundColor: Colors.white,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
            ),
            child: const Text('Ados'),
          ),
        ],
      ),
    );
  }

  Widget _infoErreserbaLerroa(String etiketa, String balioa) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 3),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(etiketa, style: const TextStyle(fontSize: 12, color: Colors.grey)),
          const SizedBox(width: 8),
          Flexible(
            child: Text(
              balioa,
              textAlign: TextAlign.right,
              style: const TextStyle(fontSize: 12, fontWeight: FontWeight.bold),
            ),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppTheme.warmBackground,
      appBar: AppBar(
        backgroundColor: AppTheme.chiantiWine,
        elevation: 0,
        title: const Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              'Erreserbatu Mahaia',
              style: TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.bold,
                color: Colors.white,
              ),
            ),
            Text(
              'T1 Jatetxea · Denbora Errealeko Erabilgarritasuna',
              style: TextStyle(fontSize: 11, color: AppTheme.parmigianoGold),
            ),
          ],
        ),
        actions: [
          ApiStatusChip(onChanged: _kargatuMahaiak),
        ],
      ),
      body: RefreshIndicator(
        color: AppTheme.chiantiWine,
        onRefresh: _kargatuMahaiak,
        child: SingleChildScrollView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.all(16),
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (_erroreMezua != null)
                  Container(
                    margin: const EdgeInsets.only(bottom: 14),
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: AppTheme.dangerBg,
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: AppTheme.dangerBorder),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.error_outline, color: AppTheme.danger, size: 22),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            _erroreMezua!,
                            style: const TextStyle(
                              fontSize: 13,
                              color: AppTheme.danger,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),

                if (_arrakastaMezua != null)
                  Container(
                    margin: const EdgeInsets.only(bottom: 14),
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: AppTheme.successBg,
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: AppTheme.successBorder),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.check_circle_outline, color: AppTheme.basilGreen, size: 22),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Text(
                            _arrakastaMezua!,
                            style: const TextStyle(
                              fontSize: 13,
                              color: AppTheme.basilGreen,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),

                // 1. Data eta Txanda
                const Text(
                  '1. Data eta Txanda',
                  style: TextStyle(
                    fontSize: 15,
                    fontWeight: FontWeight.bold,
                    color: AppTheme.darkCharcoal,
                  ),
                ),
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(14),
                    border: Border.all(color: Colors.grey.shade200),
                  ),
                  child: Column(
                    children: [
                      InkWell(
                        onTap: _aukeratuData,
                        borderRadius: BorderRadius.circular(10),
                        child: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
                          decoration: BoxDecoration(
                            border: Border.all(color: Colors.grey.shade300),
                            borderRadius: BorderRadius.circular(10),
                          ),
                          child: Row(
                            children: [
                              const Icon(Icons.calendar_today, color: AppTheme.chiantiWine, size: 20),
                              const SizedBox(width: 12),
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    const Text(
                                      'Data (Astelehenetan itxita)',
                                      style: TextStyle(fontSize: 11, color: Colors.grey),
                                    ),
                                    Text(
                                      _formatData(_hautatutakoData),
                                      style: const TextStyle(
                                        fontSize: 15,
                                        fontWeight: FontWeight.bold,
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                              const Text(
                                'Aldatu',
                                style: TextStyle(
                                  color: AppTheme.chiantiWine,
                                  fontSize: 13,
                                  fontWeight: FontWeight.w700,
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                      const SizedBox(height: 12),
                      DropdownButtonFormField<String>(
                        initialValue: _hautatutakoTxanda,
                        decoration: const InputDecoration(
                          labelText: 'Txanda',
                          prefixIcon: Icon(Icons.access_time, size: 20, color: AppTheme.chiantiWine),
                          isDense: true,
                        ),
                        items: _txandak.entries.map((entry) {
                          return DropdownMenuItem<String>(
                            value: entry.key,
                            child: Text(entry.value, style: const TextStyle(fontSize: 13)),
                          );
                        }).toList(),
                        onChanged: (val) {
                          if (val != null) {
                            setState(() {
                              _hautatutakoTxanda = val;
                              _hautatutakoMahaiaId = null;
                              _hautatutakoMahaiZenbakia = null;
                            });
                            _kargatuMahaiak();
                          }
                        },
                      ),
                    ],
                  ),
                ),

                const SizedBox(height: 16),

                // 2. Mahaikideak eta Mahaia
                const Text(
                  '2. Mahaikideak eta Mahaia',
                  style: TextStyle(
                    fontSize: 15,
                    fontWeight: FontWeight.bold,
                    color: AppTheme.darkCharcoal,
                  ),
                ),
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(14),
                    border: Border.all(color: Colors.grey.shade200),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          const Text(
                            'Pertsona Kopurua:',
                            style: TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
                          ),
                          Row(
                            children: [
                              IconButton(
                                icon: const Icon(Icons.remove_circle_outline),
                                color: AppTheme.chiantiWine,
                                onPressed: _pertsonaKopurua > 1
                                    ? () {
                                        setState(() => _pertsonaKopurua--);
                                        _kargatuMahaiak();
                                      }
                                    : null,
                              ),
                              Text(
                                '$_pertsonaKopurua',
                                style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold),
                              ),
                              IconButton(
                                icon: const Icon(Icons.add_circle_outline),
                                color: AppTheme.chiantiWine,
                                onPressed: _pertsonaKopurua < 12
                                    ? () {
                                        setState(() => _pertsonaKopurua++);
                                        _kargatuMahaiak();
                                      }
                                    : null,
                              ),
                            ],
                          ),
                        ],
                      ),
                      const Divider(height: 16),
                      const Text(
                        'Jatetxeko Eremua:',
                        style: TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
                      ),
                      const SizedBox(height: 6),
                      SingleChildScrollView(
                        scrollDirection: Axis.horizontal,
                        child: Row(
                          children: _kokapenak.map((kok) {
                            final hautatuta = _hautatutakoKokapena == kok;
                            return Padding(
                              padding: const EdgeInsets.only(right: 6),
                              child: ChoiceChip(
                                label: Text(kok),
                                selected: hautatuta,
                                selectedColor: AppTheme.chiantiWine,
                                backgroundColor: Colors.white,
                                showCheckmark: false,
                                labelStyle: TextStyle(
                                  color: hautatuta ? Colors.white : AppTheme.darkCharcoal,
                                  fontWeight: hautatuta ? FontWeight.bold : FontWeight.normal,
                                  fontSize: 12,
                                ),
                                side: BorderSide(
                                  color: hautatuta ? AppTheme.chiantiWine : Colors.grey.shade300,
                                ),
                                onSelected: (val) {
                                  if (val) {
                                    setState(() {
                                      _hautatutakoKokapena = kok;
                                      _hautatutakoMahaiaId = null;
                                      _hautatutakoMahaiZenbakia = null;
                                    });
                                    _kargatuMahaiak();
                                  }
                                },
                              ),
                            );
                          }).toList(),
                        ),
                      ),
                      const SizedBox(height: 12),
                      if (_kargatzenMahaiak)
                        const Padding(
                          padding: EdgeInsets.symmetric(vertical: 8),
                          child: LinearProgressIndicator(color: AppTheme.chiantiWine),
                        )
                      else if (_mahaiakErrorea != null)
                        Container(
                          padding: const EdgeInsets.all(10),
                          decoration: BoxDecoration(
                            color: AppTheme.warningBg,
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: Row(
                            children: [
                              const Icon(Icons.wifi_off, size: 18, color: AppTheme.terracotta),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text(
                                  _mahaiakErrorea!,
                                  style: const TextStyle(fontSize: 12, color: AppTheme.warningText),
                                ),
                              ),
                              TextButton(
                                onPressed: _kargatuMahaiak,
                                child: const Text('Berriro'),
                              ),
                            ],
                          ),
                        )
                      else if (_mahaiak.isEmpty)
                        Container(
                          width: double.infinity,
                          padding: const EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: AppTheme.dangerBg,
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: const Text(
                            'Ez dago mahai librerik data, txanda eta eremu honetarako. Aukeratu beste txanda edo eremu bat.',
                            style: TextStyle(fontSize: 12, color: AppTheme.danger, fontWeight: FontWeight.w600),
                          ),
                        )
                      else ...[
                        Text(
                          'Mahai libreak (${_mahaiak.length} eskuragarri):',
                          style: TextStyle(fontSize: 12, color: Colors.grey.shade700, fontWeight: FontWeight.w600),
                        ),
                        const SizedBox(height: 8),
                        Wrap(
                          spacing: 8,
                          runSpacing: 8,
                          children: [
                            ChoiceChip(
                              label: const Text('Edozein libre (Auto)'),
                              selected: _hautatutakoMahaiaId == null,
                              selectedColor: AppTheme.basilGreen,
                              showCheckmark: false,
                              labelStyle: TextStyle(
                                fontSize: 12,
                                fontWeight: FontWeight.w600,
                                color: _hautatutakoMahaiaId == null ? Colors.white : AppTheme.darkCharcoal,
                              ),
                              onSelected: (_) {
                                setState(() {
                                  _hautatutakoMahaiaId = null;
                                  _hautatutakoMahaiZenbakia = null;
                                });
                              },
                            ),
                            ..._mahaiak.map((m) {
                              final id = (m['id'] as num?)?.toInt() ?? 0;
                              final zenb = (m['zenbakia'] as num?)?.toInt() ?? id;
                              final kokapena = m['kokapena'] as String? ?? 'Jantokia';
                              final edukiera = (m['edukiera'] as num?)?.toInt() ?? 4;
                              final selected = _hautatutakoMahaiaId == id;
                              return ChoiceChip(
                                label: Text('#$zenb · $kokapena ($edukiera pax)'),
                                selected: selected,
                                selectedColor: AppTheme.chiantiWine,
                                showCheckmark: false,
                                labelStyle: TextStyle(
                                  fontSize: 12,
                                  fontWeight: FontWeight.w600,
                                  color: selected ? Colors.white : AppTheme.darkCharcoal,
                                ),
                                onSelected: (_) {
                                  setState(() {
                                    _hautatutakoMahaiaId = id;
                                    _hautatutakoMahaiZenbakia = zenb;
                                  });
                                },
                              );
                            }),
                          ],
                        ),
                      ],
                    ],
                  ),
                ),

                const SizedBox(height: 16),

                // 3. Harremanetarako Datuak
                const Text(
                  '3. Harremanetarako Datuak',
                  style: TextStyle(
                    fontSize: 15,
                    fontWeight: FontWeight.bold,
                    color: AppTheme.darkCharcoal,
                  ),
                ),
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(14),
                    border: Border.all(color: Colors.grey.shade200),
                  ),
                  child: Column(
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: TextFormField(
                              controller: _izenaController,
                              textCapitalization: TextCapitalization.words,
                              decoration: const InputDecoration(
                                labelText: 'Izena *',
                                hintText: 'Adib.: Ane',
                                isDense: true,
                              ),
                              validator: (v) =>
                                  (v == null || v.trim().isEmpty) ? 'Izena beharrezkoa da' : null,
                            ),
                          ),
                          const SizedBox(width: 12),
                          Expanded(
                            child: TextFormField(
                              controller: _abizenaController,
                              textCapitalization: TextCapitalization.words,
                              decoration: const InputDecoration(
                                labelText: 'Abizena *',
                                hintText: 'Adib.: Etxeberria',
                                isDense: true,
                              ),
                              validator: (v) =>
                                  (v == null || v.trim().isEmpty) ? 'Abizena beharrezkoa da' : null,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      TextFormField(
                        controller: _emailController,
                        keyboardType: TextInputType.emailAddress,
                        decoration: const InputDecoration(
                          labelText: 'Emaila *',
                          hintText: 'zure.emaila@adibidea.eus',
                          isDense: true,
                        ),
                        validator: (v) =>
                            (v == null || !v.contains('@')) ? 'Email baliodun bat sartu' : null,
                      ),
                      const SizedBox(height: 12),
                      TextFormField(
                        controller: _telefonoaController,
                        keyboardType: TextInputType.phone,
                        decoration: const InputDecoration(
                          labelText: 'Telefono zenbakia *',
                          hintText: '+34 600 000 000',
                          isDense: true,
                        ),
                        validator: (v) =>
                            (v == null || v.trim().isEmpty) ? 'Telefonoa beharrezkoa da' : null,
                      ),
                      const SizedBox(height: 12),
                      TextFormField(
                        controller: _oharrakController,
                        maxLines: 2,
                        decoration: const InputDecoration(
                          labelText: 'Oharrak (alergiak, haur aulkia, ospakizuna...)',
                          isDense: true,
                        ),
                      ),
                    ],
                  ),
                ),

                const SizedBox(height: 20),

                SizedBox(
                  width: double.infinity,
                  child: ElevatedButton.icon(
                    onPressed: _bidaltzen ? null : _bidaliErreserba,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: AppTheme.chiantiWine,
                      foregroundColor: Colors.white,
                      padding: const EdgeInsets.symmetric(vertical: 16),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                      elevation: 2,
                    ),
                    icon: _bidaltzen
                        ? const SizedBox(
                            height: 18,
                            width: 18,
                            child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2),
                          )
                        : const Icon(Icons.event_available_rounded),
                    label: Text(
                      _bidaltzen ? 'Erreserba gordetzen...' : 'Erreserba Baieztatu',
                      style: const TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                    ),
                  ),
                ),

                if (_nireErreserbak.isNotEmpty) ...[
                  const SizedBox(height: 26),
                  const Text(
                    'Nire Erreserbak (Gailu honetan)',
                    style: TextStyle(
                      fontSize: 15,
                      fontWeight: FontWeight.bold,
                      color: AppTheme.darkCharcoal,
                    ),
                  ),
                  const SizedBox(height: 8),
                  ..._nireErreserbak.map(
                    (b) => Card(
                      elevation: 0.5,
                      color: Colors.white,
                      margin: const EdgeInsets.only(bottom: 8),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12),
                        side: BorderSide(color: Colors.grey.shade200),
                      ),
                      child: ListTile(
                        leading: CircleAvatar(
                          backgroundColor: AppTheme.successBg,
                          child: Text(
                            '#${b.mahaiZenbakia}',
                            style: const TextStyle(
                              color: AppTheme.basilGreen,
                              fontWeight: FontWeight.bold,
                              fontSize: 12,
                            ),
                          ),
                        ),
                        title: Text(
                          '${b.data} · ${_txandak[b.txanda]?.split(' (').first ?? b.txanda}',
                          style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 13),
                        ),
                        subtitle: Text(
                          '${b.pertsonaKopurua} pax · ${b.kokapena.isNotEmpty ? b.kokapena : 'Mahaia #${b.mahaiZenbakia}'} · ${b.bezeroIzena}',
                          style: const TextStyle(fontSize: 12),
                        ),
                        trailing: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                          decoration: BoxDecoration(
                            color: AppTheme.successBg,
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: Text(
                            b.egoera,
                            style: const TextStyle(
                              fontSize: 10,
                              fontWeight: FontWeight.bold,
                              color: AppTheme.basilGreen,
                            ),
                          ),
                        ),
                      ),
                    ),
                  ),
                ],
                const SizedBox(height: 24),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
