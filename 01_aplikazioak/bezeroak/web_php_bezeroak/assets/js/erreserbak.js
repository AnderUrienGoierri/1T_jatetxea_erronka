/**
 * JATETXEA - Mahaiak eta Erreserben Kudeaketa (erreserbak.js)
 */

/**
 * Erreserben dataren hautatzailean gutxieneko data gaurkoan finkatzen du.
 */
function hasieratuDataAukeratzailea() {
  const dataInput = document.getElementById("erreserba-data");
  if (dataInput) {
    const gaur = new Date().toISOString().split("T")[0];
    dataInput.min = gaur;
    if (!dataInput.value) {
      dataInput.value = gaur;
    }
  }
}
