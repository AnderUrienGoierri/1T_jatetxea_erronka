package eus.goierri.jatetxea.admin.controller;

/**
 * Gerente aplikazioko pantaila freskagarri guztiek betetzen duten interfazea (OOP polimorfismoa).
 */
public interface PantailaFreskagarria {
    void freskatu();

    String lortuPantailaIzena();

    default void garbitu() {
        // Tenporizadore edo baliabide aktiboak dituzten pantailek gainidatzi dezakete
    }
}
