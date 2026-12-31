import 'package:flutter/material.dart';
import '../../services/api_service.dart';
import '../../theme/app_theme.dart';
import 'server_settings_dialog.dart';

class ApiStatusChip extends StatelessWidget {
  final VoidCallback? onChanged;

  const ApiStatusChip({super.key, this.onChanged});

  @override
  Widget build(BuildContext context) {
    return ValueListenableBuilder<ApiConnectionStatus>(
      valueListenable: ApiService.connectionStatus,
      builder: (context, status, _) {
        final dotColor = status.isHealthy
            ? const Color(0xFF4ADE80)
            : (status.apiConnected ? AppTheme.parmigianoGold : const Color(0xFFF87171));
        final shortLabel = status.isHealthy
            ? (status.activeLabel.contains('Eskola')
                ? 'Eskola'
                : (status.activeLabel.contains('VM') ? 'VM' : 'Online'))
            : (status.apiConnected ? 'DB!' : 'Offline');

        return Padding(
          padding: const EdgeInsets.only(right: 10),
          child: InkWell(
            borderRadius: BorderRadius.circular(20),
            onTap: () async {
              final changed = await showDialog<bool>(
                context: context,
                builder: (_) => const ServerSettingsDialog(),
              );
              if (changed == true) {
                onChanged?.call();
              }
            },
            child: Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
              decoration: BoxDecoration(
                color: Colors.white.withValues(alpha: 0.14),
                borderRadius: BorderRadius.circular(20),
                border: Border.all(color: Colors.white.withValues(alpha: 0.25)),
              ),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Container(
                    width: 8,
                    height: 8,
                    decoration: BoxDecoration(
                      color: dotColor,
                      shape: BoxShape.circle,
                    ),
                  ),
                  const SizedBox(width: 6),
                  Text(
                    shortLabel,
                    style: const TextStyle(
                      color: Colors.white,
                      fontSize: 11,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(width: 4),
                  const Icon(Icons.tune_rounded, color: AppTheme.parmigianoGold, size: 14),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
