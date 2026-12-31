import 'package:flutter/material.dart';
import '../services/api_service.dart';
import '../theme/app_theme.dart';
import 'widgets/api_status_chip.dart';

class InfoScreen extends StatefulWidget {
  const InfoScreen({super.key});

  @override
  State<InfoScreen> createState() => _InfoScreenState();
}

class _InfoScreenState extends State<InfoScreen> {
  final TextEditingController _urlController = TextEditingController();
  bool _egiaztatzen = false;

  @override
  void initState() {
    super.initState();
    _urlController.text = ApiService.baseUrl;
    ApiService.connectionStatus.addListener(_syncUrlField);
  }

  void _syncUrlField() {
    if (mounted && _urlController.text != ApiService.baseUrl) {
      _urlController.text = ApiService.baseUrl;
    }
  }

  @override
  void dispose() {
    ApiService.connectionStatus.removeListener(_syncUrlField);
    _urlController.dispose();
    super.dispose();
  }

  Future<void> _autoBilatu() async {
    setState(() => _egiaztatzen = true);
    await ApiService.setAutoMode(true);
    if (!mounted) return;
    setState(() {
      _urlController.text = ApiService.baseUrl;
      _egiaztatzen = false;
    });
  }

  Future<void> _egiaztatuEskuz() async {
    setState(() => _egiaztatzen = true);
    await ApiService.setBaseUrl(_urlController.text.trim(), disableAutoMode: true);
    await ApiService.checkHealth();
    if (!mounted) return;
    setState(() {
      _urlController.text = ApiService.baseUrl;
      _egiaztatzen = false;
    });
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
              'Jatetxearen Informazioa',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold, color: Colors.white),
            ),
            Text(
              'T1 Jatetxea · Osteria & Parrilla',
              style: TextStyle(fontSize: 11, color: AppTheme.parmigianoGold),
            ),
          ],
        ),
        actions: const [
          ApiStatusChip(),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Aurkezpen txartela
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                gradient: const LinearGradient(
                  colors: [AppTheme.chiantiWine, Color(0xFF5A0C23)],
                  begin: Alignment.topLeft,
                  end: Alignment.bottomRight,
                ),
                borderRadius: BorderRadius.circular(16),
                boxShadow: [
                  BoxShadow(
                    color: AppTheme.chiantiWine.withValues(alpha: 0.25),
                    blurRadius: 10,
                    offset: const Offset(0, 4),
                  ),
                ],
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    decoration: BoxDecoration(
                      color: AppTheme.parmigianoGold,
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: const Text(
                      'EST. 2026 · GOIERRI',
                      style: TextStyle(
                        fontSize: 10,
                        fontWeight: FontWeight.w900,
                        color: AppTheme.darkCharcoal,
                        letterSpacing: 1.1,
                      ),
                    ),
                  ),
                  const SizedBox(height: 12),
                  const Text(
                    'T1 JATETXEA',
                    style: TextStyle(
                      fontSize: 24,
                      fontWeight: FontWeight.w900,
                      color: Colors.white,
                      letterSpacing: 1.5,
                    ),
                  ),
                  const Text(
                    'Osteria & Parrilla Italo-Vasca',
                    style: TextStyle(
                      fontSize: 14,
                      color: AppTheme.parmigianoGold,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                  const SizedBox(height: 12),
                  Text(
                    'Euskal sukaldaritza tradizionala eta parrillaren arteko topagunea Goierrin. '
                    'Kontsultatu gure karta digitala, erreserbatu mahaia denbora errealean eta '
                    'partekatu zure esperientzia tiket-kodearekin.',
                    style: TextStyle(
                      fontSize: 12.5,
                      color: Colors.white.withValues(alpha: 0.92),
                      height: 1.5,
                    ),
                  ),
                ],
              ),
            ),

            const SizedBox(height: 18),

            // Ordutegia
            _buildInfoAtala(
              titulua: 'Ordutegiak eta Txandak',
              ikonoa: Icons.access_time_rounded,
              edukia: Column(
                children: [
                  _buildOrdutegiLerroa('Bazkaria (1. / 2. txanda)', '13:30 - 15:00 | 15:00 - 16:30'),
                  const Divider(height: 12),
                  _buildOrdutegiLerroa('Afaria (1. / 2. txanda)', '20:30 - 22:00 | 22:00 - 23:30'),
                  const Divider(height: 12),
                  _buildOrdutegiLerroa(
                    'Astelehenetan',
                    'ITXITA (Atseden eguna)',
                    kolorea: AppTheme.terracotta,
                  ),
                ],
              ),
            ),

            const SizedBox(height: 16),

            // Kokapena eta Kontaktua
            _buildInfoAtala(
              titulua: 'Kokapena eta Kontaktua',
              ikonoa: Icons.location_on_outlined,
              edukia: Column(
                children: [
                  _buildKontaktuLerroa(Icons.place_outlined, 'Helbidea', 'Kale Nagusia 14, Ordizia (Gipuzkoa)'),
                  const Divider(height: 12),
                  _buildKontaktuLerroa(Icons.phone_outlined, 'Telefonoa', '+34 943 12 34 56'),
                  const Divider(height: 12),
                  _buildKontaktuLerroa(Icons.email_outlined, 'Emaila', 'kontaktua@t1jatetxea.eus'),
                ],
              ),
            ),

            const SizedBox(height: 16),

            // Zerbitzariaren Ezarpenak (Eskola DMZ / VM-PC Tailscale)
            _buildInfoAtala(
              titulua: 'Zerbitzariaren Konexioa (Eskola / VM)',
              ikonoa: Icons.settings_ethernet_rounded,
              edukia: ValueListenableBuilder<ApiConnectionStatus>(
                valueListenable: ApiService.connectionStatus,
                builder: (context, status, _) {
                  return Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Container(
                        width: double.infinity,
                        padding: const EdgeInsets.all(10),
                        decoration: BoxDecoration(
                          color: status.isHealthy ? AppTheme.successBg : AppTheme.dangerBg,
                          borderRadius: BorderRadius.circular(10),
                          border: Border.all(
                            color: status.isHealthy ? AppTheme.successBorder : AppTheme.dangerBorder,
                          ),
                        ),
                        child: Row(
                          children: [
                            Icon(
                              status.isHealthy ? Icons.cloud_done_rounded : Icons.cloud_off_rounded,
                              size: 20,
                              color: status.isHealthy ? AppTheme.basilGreen : AppTheme.danger,
                            ),
                            const SizedBox(width: 10),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    '${status.activeLabel}${status.autoMode ? ' (Auto)' : ''}',
                                    style: TextStyle(
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.bold,
                                      color: status.isHealthy ? AppTheme.basilGreen : AppTheme.danger,
                                    ),
                                  ),
                                  Text(
                                    status.message,
                                    style: TextStyle(
                                      fontSize: 11,
                                      color: status.isHealthy ? Colors.green.shade900 : Colors.red.shade900,
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ],
                        ),
                      ),
                      const SizedBox(height: 12),
                      TextField(
                        controller: _urlController,
                        decoration: InputDecoration(
                          isDense: true,
                          prefixIcon: const Icon(Icons.link, size: 20),
                          border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                          labelText: 'REST API URL',
                          hintText: 'http://100.123.223.123:5050/api/v1',
                        ),
                      ),
                      const SizedBox(height: 10),
                      Wrap(
                        spacing: 6,
                        runSpacing: 6,
                        children: ApiService.presets.map((preset) {
                          final active = _urlController.text.trim() == preset.url;
                          return ActionChip(
                            backgroundColor: active ? AppTheme.brandLight : null,
                            side: BorderSide(
                              color: active ? AppTheme.chiantiWine : Colors.grey.shade300,
                            ),
                            label: Text(
                              preset.label,
                              style: TextStyle(
                                fontSize: 11,
                                fontWeight: active ? FontWeight.bold : FontWeight.normal,
                                color: active ? AppTheme.chiantiWine : AppTheme.darkCharcoal,
                              ),
                            ),
                            onPressed: () {
                              _urlController.text = preset.url;
                              _egiaztatuEskuz();
                            },
                          );
                        }).toList(),
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: _egiaztatzen ? null : _autoBilatu,
                              icon: const Icon(Icons.auto_fix_high_rounded, size: 16),
                              label: const Text('Auto (Eskola -> VM)', style: TextStyle(fontSize: 12)),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed: _egiaztatzen ? null : _egiaztatuEskuz,
                              style: ElevatedButton.styleFrom(
                                backgroundColor: AppTheme.chiantiWine,
                                foregroundColor: Colors.white,
                                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                              ),
                              icon: _egiaztatzen
                                  ? const SizedBox(
                                      width: 14,
                                      height: 14,
                                      child: CircularProgressIndicator(color: Colors.white, strokeWidth: 2),
                                    )
                                  : const Icon(Icons.check_rounded, size: 16),
                              label: const Text('Gorde eta Probatu', style: TextStyle(fontSize: 12)),
                            ),
                          ),
                        ],
                      ),
                    ],
                  );
                },
              ),
            ),

            const SizedBox(height: 24),
            Center(
              child: Text(
                'T1 Jatetxea v1.0.0 · Bezeroen Aplikazio Digitala',
                style: TextStyle(fontSize: 11, color: Colors.grey.shade500),
              ),
            ),
            const SizedBox(height: 16),
          ],
        ),
      ),
    );
  }

  Widget _buildInfoAtala({
    required String titulua,
    required IconData ikonoa,
    required Widget edukia,
  }) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: Colors.grey.shade200),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(ikonoa, color: AppTheme.chiantiWine, size: 20),
              const SizedBox(width: 8),
              Text(
                titulua,
                style: const TextStyle(
                  fontSize: 15,
                  fontWeight: FontWeight.bold,
                  color: AppTheme.darkCharcoal,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          edukia,
        ],
      ),
    );
  }

  Widget _buildOrdutegiLerroa(String eguna, String orduak, {Color? kolorea}) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Flexible(
          child: Text(eguna, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
        ),
        const SizedBox(width: 8),
        Text(
          orduak,
          style: TextStyle(
            fontSize: 12,
            fontWeight: FontWeight.w500,
            color: kolorea ?? Colors.grey.shade700,
          ),
        ),
      ],
    );
  }

  Widget _buildKontaktuLerroa(IconData ikonoa, String etiketa, String balioa) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Icon(ikonoa, size: 16, color: Colors.grey.shade600),
        const SizedBox(width: 10),
        SizedBox(
          width: 72,
          child: Text(etiketa, style: const TextStyle(fontSize: 12, color: Colors.grey)),
        ),
        Expanded(
          child: Text(balioa, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
        ),
      ],
    );
  }
}
