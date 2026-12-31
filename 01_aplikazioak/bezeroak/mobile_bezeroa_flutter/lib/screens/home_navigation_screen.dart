import 'package:flutter/material.dart';
import '../theme/app_theme.dart';
import 'karta_screen.dart';
import 'erreserbak_screen.dart';
import 'iritziak_screen.dart';
import 'info_screen.dart';

class HomeNavigationScreen extends StatefulWidget {
  const HomeNavigationScreen({super.key});

  @override
  State<HomeNavigationScreen> createState() => _HomeNavigationScreenState();
}

class _HomeNavigationScreenState extends State<HomeNavigationScreen> {
  int _oraingoIndizea = 0;

  final List<Widget> _pantailak = const [
    KartaScreen(),
    ErreserbakScreen(),
    IritziakScreen(),
    InfoScreen(),
  ];

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: IndexedStack(
        index: _oraingoIndizea,
        children: _pantailak,
      ),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _oraingoIndizea,
        onDestinationSelected: (indizea) =>
            setState(() => _oraingoIndizea = indizea),
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.white,
        indicatorColor: AppTheme.brandLight,
        elevation: 6,
        shadowColor: Colors.black26,
        destinations: const [
          NavigationDestination(
            icon: Icon(Icons.restaurant_menu_outlined),
            selectedIcon: Icon(Icons.restaurant_menu, color: AppTheme.brandPrimary),
            label: 'Karta',
          ),
          NavigationDestination(
            icon: Icon(Icons.calendar_month_outlined),
            selectedIcon: Icon(Icons.calendar_month, color: AppTheme.brandPrimary),
            label: 'Erreserbak',
          ),
          NavigationDestination(
            icon: Icon(Icons.star_outline_rounded),
            selectedIcon: Icon(Icons.star_rounded, color: AppTheme.brandPrimary),
            label: 'Iritziak',
          ),
          NavigationDestination(
            icon: Icon(Icons.info_outline_rounded),
            selectedIcon: Icon(Icons.info_rounded, color: AppTheme.brandPrimary),
            label: 'Informazioa',
          ),
        ],
      ),
    );
  }
}
