package eus.goierri.jatetxea.admin.api;

import eus.goierri.jatetxea.admin.model.Faktura;
import eus.goierri.jatetxea.admin.model.FinantzaLaburpena;
import eus.goierri.jatetxea.admin.model.KudeatzaileErabiltzailea;
import eus.goierri.jatetxea.admin.model.Langilea;
import eus.goierri.jatetxea.admin.model.Platera;
import eus.goierri.jatetxea.admin.model.TxatEgoera;
import eus.goierri.jatetxea.admin.model.TxatMezua;

import java.io.IOException;
import java.nio.file.Path;
import java.util.List;

/**
 * REST API bezeroaren kontratu-interfazea (OOP abstrakzioa eta testagarritasuna).
 */
public interface ApiKontratua {
    String lortuOinarriUrla();

    String lortuMediaUrla(String irudiErreferentzia);

    ApiBezeroa.ApiOsasuna egiaztatuOsasuna() throws IOException, InterruptedException;

    KudeatzaileErabiltzailea saioaHasi(String erabiltzailea, String pasahitza) throws IOException, InterruptedException;

    <T> List<T> lortuZerrenda(String bidea, Class<T> mota) throws IOException, InterruptedException;

    <T> T lortuDatua(String bidea, Class<T> mota) throws IOException, InterruptedException;

    void bidaliPost(String bidea, Object gorputza) throws IOException, InterruptedException;

    <T> T bidaliPostDatua(String bidea, Object gorputza, Class<T> mota) throws IOException, InterruptedException;

    void bidaliPut(String bidea, Object gorputza) throws IOException, InterruptedException;

    void ezabatu(String bidea) throws IOException, InterruptedException;

    Platera igoPlaterIrudia(int plateraId, Path fitxategia) throws IOException, InterruptedException;

    Platera ezabatuPlaterIrudia(int plateraId) throws IOException, InterruptedException;

    default Langilea igoLangileIrudia(int langileaId, Path fitxategia) throws IOException, InterruptedException {
        throw new UnsupportedOperationException("igoLangileIrudia ez dago inplementatuta");
    }

    default Langilea ezabatuLangileIrudia(int langileaId) throws IOException, InterruptedException {
        throw new UnsupportedOperationException("ezabatuLangileIrudia ez dago inplementatuta");
    }

    List<Faktura> lortuFakturak(String mota) throws IOException, InterruptedException;

    FinantzaLaburpena lortuFinantzaLaburpena() throws IOException, InterruptedException;

    void sortuFaktura(Object gorputza) throws IOException, InterruptedException;

    void aldatuFakturaEgoera(int id, String egoera) throws IOException, InterruptedException;

    ApiBezeroa.ZerbitzuEgoera lortuZerbitzuEgoera() throws IOException, InterruptedException;

    void eguneratuLangileTxata(int id, boolean txataAktibo) throws IOException, InterruptedException;

    void eguneratuLangileAktibo(int id, boolean aktibo) throws IOException, InterruptedException;

    TxatEgoera lortuTxatEgoera(int langileaId) throws IOException, InterruptedException;

    List<TxatMezua> lortuTxatMezuak(String gela, Integer langileaId) throws IOException, InterruptedException;

    void bidaliTxatMezua(int langileaId, String gela, String testua) throws IOException, InterruptedException;
}
