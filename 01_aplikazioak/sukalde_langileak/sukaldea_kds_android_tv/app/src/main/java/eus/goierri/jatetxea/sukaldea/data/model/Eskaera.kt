package eus.goierri.jatetxea.sukaldea.data.model

import com.google.gson.annotations.SerializedName

data class Eskaera(
    @SerializedName("id")
    val id: Int,
    @SerializedName(value = "mahaiaId", alternate = ["mahaia_id"])
    val mahaiaId: Int? = null,
    @SerializedName(value = "mahaiZenbakia", alternate = ["mahai_zenbakia", "mahaiaZenbakia", "mahaia_zenbakia"])
    val mahaiZenbakia: Int? = null,
    @SerializedName("mahaiaTestua")
    val mahaiaTestua: String? = null,
    @SerializedName(value = "langileaId", alternate = ["langilea_id"])
    val langileaId: Int? = null,
    @SerializedName(value = "langileIzena", alternate = ["langile_izena", "langileaIzena", "langilea_izena"])
    val langileIzena: String? = null,
    @SerializedName("egoera")
    val egoera: String = "Sukaldean",
    @SerializedName(value = "sortzeData", alternate = ["sortze_data"])
    val sortzeData: String? = null,
    @SerializedName("sukaldekoPlaterKopurua")
    val sukaldekoPlaterKopurua: Int = 0,
    @SerializedName("lerroak")
    val lerroak: List<EskaeraLerroa> = emptyList()
) {
    val mahaiaErakutsi: String
        get() = mahaiaTestua ?: if (mahaiZenbakia != null) "Mahaia $mahaiZenbakia" else "Mahaia -"

    val langileaErakutsi: String
        get() = langileIzena ?: "Zerbitzaria"

    val orduaErakutsi: String
        get() {
            val d = sortzeData ?: ""
            return if (d.contains("T")) d.substringAfter("T").take(5)
            else if (d.contains(" ")) d.substringAfter(" ").take(5)
            else d
        }
}
