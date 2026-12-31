import 'package:flutter/material.dart';
import '../../services/api_service.dart';
import '../../theme/app_theme.dart';

class ServerSettingsDialog extends StatefulWidget {
  const ServerSettingsDialog({super.key});

  @override
  State<ServerSettingsDialog> createState() => _ServerSettingsDialogState();
}

class _ServerSettingsDialogState extends State<ServerSettingsDialog> {
  late TextEditingController _controller;
  late bool _autoMode;
  bool _probakEgiten = false;
  String? _emaitzaMezua;
  bool _arrakasta = false;

  @override
  void initState() {
    super.initState();
    _autoMode = ApiService.autoMode;
    _controller = TextEditingController(text: ApiService.baseUrl);
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _autoScan() async {
    setState(() {
      _probakEgiten = true;
      _emaitzaMezua = null;
    });

    await ApiService.setAutoMode(true);
    final (apiOk, dbOk, msg) = await ApiService.autoResolveBestServer();

    if (!mounted) return;
    setState(() {
      _probakEgiten = false;
      _autoMode = true;
      _controller.text = ApiService.baseUrl;
      _arrakasta = apiOk && dbOk;
      _emaitzaMezua = msg;
    });
  }

  Future<void> _testManualConnection() async {
    setState(() {
      _probakEgiten = true;
      _emaitzaMezua = null;
    });

    await ApiService.setBaseUrl(_controller.text, disableAutoMode: true);
    final (apiOk, dbOk, msg) = await ApiService.checkHealth();

    if (!mounted) return;
    setState(() {
      _probakEgiten = false;
      _autoMode = false;
      _controller.text = ApiService.baseUrl;
      _arrakasta = apiOk && dbOk;
      _emaitzaMezua = msg;
    });
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      title: const Row(
        children: [
          Icon(Icons.settings_ethernet_rounded, color: AppTheme.chiantiWine),
          SizedBox(width: 8),
          Expanded(
            child: Text(
              'API Zerbitzariaren Ezarpenak',
              style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
            ),
          ),
        ],
      ),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
              decoration: BoxDecoration(
                color: AppTheme.warmBackground,
                borderRadius: BorderRadius.circular(10),
                border: Border.all(color: Colors.grey.shade300),
              ),
              child: Row(
                children: [
                  const Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Modu Automatikoa (Eskola -> VM)',
                          style: TextStyle(fontSize: 12.5, fontWeight: FontWeight.bold),
                        ),
                        Text(
                          'Eskolako DMZ itzalita badago, VM/PC APIra igarotzen da.',
                          style: TextStyle(fontSize: 11, color: Colors.grey),
                        ),
                      ],
                    ),
                  ),
                  Switch(
                    value: _autoMode,
                    activeThumbColor: AppTheme.chiantiWine,
                    onChanged: (val) async {
                      setState(() => _autoMode = val);
                      if (val) {
                        await _autoScan();
                      }
                    },
                  ),
                ],
              ),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _controller,
              decoration: const InputDecoration(
                labelText: 'API Helbidea (URL)',
                hintText: 'http://100.123.223.123:5050/api/v1',
                prefixIcon: Icon(Icons.link, size: 20),
                border: OutlineInputBorder(),
                isDense: true,
              ),
              keyboardType: TextInputType.url,
              onChanged: (_) {
                if (_autoMode) setState(() => _autoMode = false);
              },
            ),
            const SizedBox(height: 12),
            const Text(
              'Aukera Azkarrak (Tailscale / Sarea):',
              style: TextStyle(fontSize: 12, fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 6),
            Wrap(
              spacing: 6,
              runSpacing: 6,
              children: ApiService.presets.map((preset) {
                final isCurrent = _controller.text.trim() == preset.url;
                return ActionChip(
                  backgroundColor: isCurrent ? AppTheme.brandLight : null,
                  side: BorderSide(
                    color: isCurrent ? AppTheme.chiantiWine : Colors.grey.shade300,
                  ),
                  label: Text(
                    preset.label,
                    style: TextStyle(
                      fontSize: 11.5,
                      fontWeight: isCurrent ? FontWeight.bold : FontWeight.normal,
                      color: isCurrent ? AppTheme.chiantiWine : AppTheme.darkCharcoal,
                    ),
                  ),
                  onPressed: () {
                    setState(() {
                      _autoMode = false;
                      _controller.text = preset.url;
                    });
                  },
                );
              }).toList(),
            ),
            if (_emaitzaMezua != null) ...[
              const SizedBox(height: 14),
              Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: _arrakasta ? AppTheme.successBg : AppTheme.dangerBg,
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(
                    color: _arrakasta ? AppTheme.successBorder : AppTheme.dangerBorder,
                  ),
                ),
                child: Row(
                  children: [
                    Icon(
                      _arrakasta ? Icons.check_circle : Icons.error,
                      color: _arrakasta ? AppTheme.basilGreen : AppTheme.danger,
                      size: 20,
                    ),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        _emaitzaMezua!,
                        style: TextStyle(
                          fontSize: 12,
                          color: _arrakasta ? AppTheme.basilGreen : AppTheme.danger,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, false),
          child: const Text('Utzi'),
        ),
        OutlinedButton(
          onPressed: _probakEgiten ? null : (_autoMode ? _autoScan : _testManualConnection),
          child: _probakEgiten
              ? const SizedBox(
                  width: 14,
                  height: 14,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : Text(_autoMode ? 'Bilatu Auto' : 'Probatu'),
        ),
        ElevatedButton(
          style: ElevatedButton.styleFrom(
            backgroundColor: AppTheme.chiantiWine,
            foregroundColor: Colors.white,
          ),
          onPressed: _probakEgiten
              ? null
              : () async {
                  if (_autoMode) {
                    await ApiService.setAutoMode(true);
                  } else {
                    await ApiService.setBaseUrl(_controller.text, disableAutoMode: true);
                    await ApiService.checkHealth();
                  }
                  if (context.mounted) {
                    Navigator.pop(context, true);
                  }
                },
          child: const Text('Gorde'),
        ),
      ],
    );
  }
}
