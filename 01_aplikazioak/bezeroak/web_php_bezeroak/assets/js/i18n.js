/**
 * JATETXEA - Hizkuntza Sistema Profesionala (i18n.js)
 * 5 hizkuntza: Euskara (eu), Español (es), English (en), Italiano (it), 中文 (zh)
 */

(function () {
  const SUPPORTED_LANGS = ["eu", "es", "en", "it", "zh"];

  const LANG_META = {
    eu: { code: "EU", label: "Euskara", htmlLang: "eu", flag: "assets/img/flags/eu.svg" },
    es: { code: "ES", label: "Español", htmlLang: "es", flag: "assets/img/flags/es.svg" },
    en: { code: "EN", label: "English", htmlLang: "en", flag: "assets/img/flags/en.svg" },
    it: { code: "IT", label: "Italiano", htmlLang: "it", flag: "assets/img/flags/it.svg" },
    zh: { code: "中文", label: "中文 (简体)", htmlLang: "zh-CN", flag: "assets/img/flags/zh.svg" },
  };

  const TRANSLATIONS = {
    eu: {
      "page.title": "T1 Jatetxea · Osteria eta Parrilla | Italiar-Euskaldun Gastronomia",
      "brand.subtitle": "OSTERIA ETA PARRILLA · ITALO-EUSKALDUNA",
      "nav.menu": "Karta",
      "nav.reserve": "Erreserba",
      "nav.reviews": "Iritziak",
      "nav.contact": "Kontaktua",
      "settings.aria": "Ezarpenak",
      "lang.aria": "Hizkuntza aukeratu",
      "theme.dark": "Modu Iluna",
      "theme.light": "Modu Argia",

      "hero.tag": "Bi tradizio, artisautza bakarra",
      "hero.titleMain": "T1 Jatetxea",
      "hero.titleSub": "Osteria eta Parrilla",
      "hero.desc": "Euskal parrillako txingarren indarra eta Italiako egur-labe toskanarra uztartuz.",
      "hero.btnReserve": "Mahaia Erreserbatu",
      "hero.btnMenu": "Gure Karta Ikusi",

      "menu.title": "Gure Karta",
      "menu.subtitle": "Bi munduetako lehengai gorenekin prestatua: euskal parrillako haragi eta arrainak, italiar pasta freskoak eta ardo hautatuak",
      "menu.totalSuffix": "aukera",
      "menu.empty": "Ez dago platerik erabilgarri edo REST APIa ez dago martxan.",
      "menu.soldOut": "Agortuta",
      "menu.allergensLabel": "Alergenoak",
      "menu.ingredientsLabel": "Osagaiak:",
      "menu.allergenReg": "EB 1169/2011 Araudia",
      "menu.minUnit": "min",

      "cat.Guztiak": "Guztiak",
      "cat.Sarrerakoa": "Sarrerakoak",
      "cat.Lehena": "Lehen Platerak",
      "cat.Pastak": "Pastak",
      "cat.Bigarrena": "Bigarren Platerak",
      "cat.Postrea": "Postreak",
      "cat.Edaria": "Edariak",
      "cat.EdariGuztiak": "Edari Guztiak",
      "cat.Urak": "Urak",
      "cat.Freskagarriak": "Freskagarriak",
      "cat.Garagardoak": "Garagardoak",
      "cat.Sagardoak": "Sagardoak",
      "cat.Ardoak": "Ardoak",
      "cat.Kafeak": "Kafeak",
      "cat.Infusioak": "Infusioak",
      "cat.Likoreak": "Likoreak",
      "cat.Konbinatuak": "Konbinatuak",
      "cat.Koktailak": "Koktailak",

      "res.title": "Mahai Erreserba",
      "res.subtitle": "Aukeratu zure data, txanda eta mahaia unean bertako baieztapenarekin",
      "res.formTitle": "Erreserbaren Datuak",
      "res.date": "Data (*):",
      "res.shift": "Txanda (*):",
      "res.shift.b1": "Bazkaria 1 (13:00 - 14:30)",
      "res.shift.b2": "Bazkaria 2 (14:45 - 16:30)",
      "res.shift.a1": "Afaria 1 (20:30 - 22:00)",
      "res.shift.a2": "Afaria 2 (22:15 - 00:00)",
      "res.guests": "Mahaikide Kopurua (*):",
      "res.table": "Mahaia (*):",
      "res.tablePlaceholder": "-- Hautatu mahaia --",
      "res.firstName": "Izena (*):",
      "res.firstNamePh": "Adib. Ane",
      "res.lastName": "Abizena:",
      "res.lastNamePh": "Adib. Iparragirre",
      "res.email": "E-posta helbidea (*):",
      "res.emailPh": "ane@adibidea.eus",
      "res.phone": "Telefonoa:",
      "res.notes": "Oharrak edo Alergiak:",
      "res.notesPh": "Aulki gehigarria, ospakizuna, gluten intolerantea...",
      "res.submit": "Erreserba Baieztatu",
      "res.rulesTitle": "Jantokiko Arauak eta Ordutegiak",
      "res.rulesIntro": "Gure zerbitzua ahalik eta ondoen antolatzeko eta elikagaien alferrik galtzea saihesteko, mahai bakoitza txandaka kudeatzen da:",
      "res.shiftLabel.b1": "Bazkaria 1:",
      "res.shiftLabel.b2": "Bazkaria 2:",
      "res.shiftLabel.a1": "Afaria 1:",
      "res.shiftLabel.a2": "Afaria 2:",
      "res.importantPrefix": "Garrantzitsua:",
      "res.importantBody": "Mahai bererako eta txanda bererako eskaera bat baino gehiago jasotzen bada aldi berean, sistemak lehentasuna lehenengoari emango dio (409 Conflict kudeaketa transakzionala).",

      "rev.title": "Bezeroen Balorazioak",
      "rev.subtitle": "Gure bezeroek partekatutako esperientziak eta iritziak",
      "rev.countSuffix": "bezeroren balorazioak",
      "rev.latestTitle": "Azken Iritziak",
      "rev.empty": "Oraindik ez dago iritzirik. Izan zaitez lehena zure esperientzia partekatzen!",
      "rev.verified": "Egiaztatua",
      "rev.formTitle": "Utzi Zure Balorazioa",
      "rev.ticket": "Tiket-kodea (*):",
      "rev.ticketPh": "Adib. TK-20261214-0001 (ordainagirian agertzen dena)",
      "rev.email": "E-posta helbidea (*):",
      "rev.emailPh": "zure.emaila@adibidea.eus",
      "rev.name": "Izena:",
      "rev.namePh": "Zure izena",
      "rev.rating": "Puntuazioa (*):",
      "rev.r5": "★★★★★ - Bikaina (5/5)",
      "rev.r4": "★★★★☆ - Oso ona (4/5)",
      "rev.r3": "★★★☆☆ - Ona (3/5)",
      "rev.r2": "★★☆☆☆ - Hobetzekoa (2/5)",
      "rev.r1": "★☆☆☆☆ - Eskasa (1/5)",
      "rev.r0": "☆☆☆☆☆ - Oso txarra (0/5)",
      "rev.comment": "Iruzkina:",
      "rev.commentPh": "Nola joan da zure esperientzia?",
      "rev.submit": "Iritzia Bidali",

      "contact.title": "Kokapena eta Harremana",
      "contact.subtitle": "Zure zain gaude Goierri Berrikuntza Gunean · Osteria eta Parrilla esperientziaz gozatzeko",
      "contact.addressTitle": "Helbidea",
      "contact.addressText": "Arranomendia Kalea 5 (Goierri Berrikuntza Gunea), 20240 Ordizia, Gipuzkoa",
      "contact.mapTitle": "T1 Jatetxea · Goierri Berrikuntza Gunea",
      "contact.phoneTitle": "Telefonoa",
      "contact.emailTitle": "E-posta",
      "contact.hoursTitle": "Ordutegia",
      "contact.hoursLine1": "Asteazkenetik Igandera: 13:00 - 16:30 | 20:30 - 00:00",
      "contact.hoursLine2": "(Astelehen eta astearteetan itxita)",
      "contact.openDirections": "Nola iritsi (Google Maps)",

      "footer.brandTitle": "T1 Jatetxea · Osteria eta Parrilla",
      "footer.slogan": "Bi tradizio, artisautza bakarra — Euskal Herria eta Italia sukalde berean.",
      "footer.rights": "Eskubide guztiak erreserbatuta.",
    },

    es: {
      "page.title": "T1 Jatetxea · Osteria y Parrilla | Gastronomía Italo-Vasca",
      "brand.subtitle": "OSTERIA Y PARRILLA · ITALO-VASCA",
      "nav.menu": "Carta",
      "nav.reserve": "Reserva",
      "nav.reviews": "Reseñas",
      "nav.contact": "Contacto",
      "settings.aria": "Ajustes",
      "lang.aria": "Seleccionar idioma",
      "theme.dark": "Modo Oscuro",
      "theme.light": "Modo Claro",

      "hero.tag": "Dos tradiciones, una sola artesanía",
      "hero.titleMain": "T1 Jatetxea",
      "hero.titleSub": "Osteria y Parrilla",
      "hero.desc": "Fusionando la fuerza de las brasas de la parrilla vasca con el horno de leña toscano.",
      "hero.btnReserve": "Reservar Mesa",
      "hero.btnMenu": "Ver Nuestra Carta",

      "menu.title": "Nuestra Carta",
      "menu.subtitle": "Elaborada con ingredientes selectos de ambos mundos: carnes y pescados a la brasa vasca, pastas frescas italianas y vinos seleccionados",
      "menu.totalSuffix": "opciones",
      "menu.empty": "No hay platos disponibles o la API REST no está activa.",
      "menu.soldOut": "Agotado",
      "menu.allergensLabel": "Alérgenos",
      "menu.ingredientsLabel": "Ingredientes:",
      "menu.allergenReg": "Reglamento UE 1169/2011",
      "menu.minUnit": "min",

      "cat.Guztiak": "Todos",
      "cat.Sarrerakoa": "Entrantes",
      "cat.Lehena": "Primeros Platos",
      "cat.Pastak": "Pastas",
      "cat.Bigarrena": "Segundos Platos",
      "cat.Postrea": "Postres",
      "cat.Edaria": "Bebidas",
      "cat.EdariGuztiak": "Todas las Bebidas",
      "cat.Urak": "Aguas",
      "cat.Freskagarriak": "Refrescos",
      "cat.Garagardoak": "Cervezas",
      "cat.Sagardoak": "Sidras",
      "cat.Ardoak": "Vinos",
      "cat.Kafeak": "Cafés",
      "cat.Infusioak": "Infusiones",
      "cat.Likoreak": "Licores",
      "cat.Konbinatuak": "Combinados",
      "cat.Koktailak": "Cócteles",

      "res.title": "Reserva de Mesa",
      "res.subtitle": "Elige tu fecha, turno y mesa con confirmación instantánea",
      "res.formTitle": "Datos de la Reserva",
      "res.date": "Fecha (*):",
      "res.shift": "Turno (*):",
      "res.shift.b1": "Comida 1 (13:00 - 14:30)",
      "res.shift.b2": "Comida 2 (14:45 - 16:30)",
      "res.shift.a1": "Cena 1 (20:30 - 22:00)",
      "res.shift.a2": "Cena 2 (22:15 - 00:00)",
      "res.guests": "Comensales (*):",
      "res.table": "Mesa (*):",
      "res.tablePlaceholder": "-- Selecciona una mesa --",
      "res.firstName": "Nombre (*):",
      "res.firstNamePh": "Ej. Ane",
      "res.lastName": "Apellidos:",
      "res.lastNamePh": "Ej. Iparragirre",
      "res.email": "Correo electrónico (*):",
      "res.emailPh": "ane@ejemplo.com",
      "res.phone": "Teléfono:",
      "res.notes": "Notas o Alergias:",
      "res.notesPh": "Trona adicional, celebración, intolerancia al gluten...",
      "res.submit": "Confirmar Reserva",
      "res.rulesTitle": "Normas del Comedor y Horarios",
      "res.rulesIntro": "Para organizar nuestro servicio de la mejor manera y evitar el desperdicio alimentario, cada mesa se gestiona por turnos:",
      "res.shiftLabel.b1": "Comida 1:",
      "res.shiftLabel.b2": "Comida 2:",
      "res.shiftLabel.a1": "Cena 1:",
      "res.shiftLabel.a2": "Cena 2:",
      "res.importantPrefix": "Importante:",
      "res.importantBody": "Si se reciben varias solicitudes simultáneas para la misma mesa y turno, el sistema dará prioridad a la primera (gestión transaccional 409 Conflict).",

      "rev.title": "Valoraciones de Clientes",
      "rev.subtitle": "Experiencias y opiniones compartidas por nuestros comensales",
      "rev.countSuffix": "valoraciones de clientes",
      "rev.latestTitle": "Últimas Reseñas",
      "rev.empty": "Todavía no hay reseñas. ¡Sé el primero en compartir tu experiencia!",
      "rev.verified": "Verificada",
      "rev.formTitle": "Deja Tu Valoración",
      "rev.ticket": "Código de ticket (*):",
      "rev.ticketPh": "Ej. TK-20261214-0001 (aparece en tu recibo)",
      "rev.email": "Correo electrónico (*):",
      "rev.emailPh": "tu.email@ejemplo.com",
      "rev.name": "Nombre:",
      "rev.namePh": "Tu nombre",
      "rev.rating": "Puntuación (*):",
      "rev.r5": "★★★★★ - Excelente (5/5)",
      "rev.r4": "★★★★☆ - Muy buena (4/5)",
      "rev.r3": "★★★☆☆ - Buena (3/5)",
      "rev.r2": "★★☆☆☆ - Mejorable (2/5)",
      "rev.r1": "★☆☆☆☆ - Deficiente (1/5)",
      "rev.r0": "☆☆☆☆☆ - Muy mala (0/5)",
      "rev.comment": "Comentario:",
      "rev.commentPh": "¿Cómo ha sido tu experiencia?",
      "rev.submit": "Enviar Reseña",

      "contact.title": "Ubicación y Contacto",
      "contact.subtitle": "Te esperamos en el Polo de Innovación Goierri · Vive la experiencia Osteria y Parrilla",
      "contact.addressTitle": "Dirección",
      "contact.addressText": "Arranomendia Kalea 5 (Polo de Innovación Goierri), 20240 Ordizia, Gipuzkoa",
      "contact.mapTitle": "T1 Jatetxea · Polo de Innovación Goierri",
      "contact.phoneTitle": "Teléfono",
      "contact.emailTitle": "Correo electrónico",
      "contact.hoursTitle": "Horario",
      "contact.hoursLine1": "Miércoles a Domingo: 13:00 - 16:30 | 20:30 - 00:00",
      "contact.hoursLine2": "(Cerrado lunes y martes)",
      "contact.openDirections": "Cómo llegar (Google Maps)",

      "footer.brandTitle": "T1 Jatetxea · Osteria y Parrilla",
      "footer.slogan": "Dos tradiciones, una sola artesanía — País Vasco e Italia en una misma cocina.",
      "footer.rights": "Todos los derechos reservados.",
    },

    en: {
      "page.title": "T1 Jatetxea · Osteria & Grill | Basque-Italian Gastronomy",
      "brand.subtitle": "OSTERIA & GRILL · BASQUE-ITALIAN",
      "nav.menu": "Menu",
      "nav.reserve": "Reservations",
      "nav.reviews": "Reviews",
      "nav.contact": "Contact",
      "settings.aria": "Settings",
      "lang.aria": "Select language",
      "theme.dark": "Dark Mode",
      "theme.light": "Light Mode",

      "hero.tag": "Two traditions, one craft",
      "hero.titleMain": "T1 Jatetxea",
      "hero.titleSub": "Osteria & Grill",
      "hero.desc": "Blending the power of Basque charcoal embers with the warmth of a Tuscan wood-fired oven.",
      "hero.btnReserve": "Book a Table",
      "hero.btnMenu": "Explore Our Menu",

      "menu.title": "Our Menu",
      "menu.subtitle": "Crafted with prime ingredients from both worlds: Basque grilled meats and fresh fish, artisan Italian pasta and curated wines",
      "menu.totalSuffix": "items",
      "menu.empty": "No dishes available or the REST API is currently offline.",
      "menu.soldOut": "Sold Out",
      "menu.allergensLabel": "Allergens",
      "menu.ingredientsLabel": "Ingredients:",
      "menu.allergenReg": "EU Reg. 1169/2011",
      "menu.minUnit": "min",

      "cat.Guztiak": "All",
      "cat.Sarrerakoa": "Starters",
      "cat.Lehena": "First Courses",
      "cat.Pastak": "Pasta",
      "cat.Bigarrena": "Main Courses",
      "cat.Postrea": "Desserts",
      "cat.Edaria": "Drinks",
      "cat.EdariGuztiak": "All Drinks",
      "cat.Urak": "Waters",
      "cat.Freskagarriak": "Soft Drinks",
      "cat.Garagardoak": "Beers",
      "cat.Sagardoak": "Ciders",
      "cat.Ardoak": "Wines",
      "cat.Kafeak": "Coffees",
      "cat.Infusioak": "Infusions & Tea",
      "cat.Likoreak": "Liqueurs",
      "cat.Konbinatuak": "Long Drinks",
      "cat.Koktailak": "Cocktails",

      "res.title": "Table Reservations",
      "res.subtitle": "Choose your date, seating shift and table with instant confirmation",
      "res.formTitle": "Reservation Details",
      "res.date": "Date (*):",
      "res.shift": "Seating (*):",
      "res.shift.b1": "Lunch 1 (13:00 - 14:30)",
      "res.shift.b2": "Lunch 2 (14:45 - 16:30)",
      "res.shift.a1": "Dinner 1 (20:30 - 22:00)",
      "res.shift.a2": "Dinner 2 (22:15 - 00:00)",
      "res.guests": "Guests (*):",
      "res.table": "Table (*):",
      "res.tablePlaceholder": "-- Select a table --",
      "res.firstName": "First Name (*):",
      "res.firstNamePh": "e.g. Ane",
      "res.lastName": "Last Name:",
      "res.lastNamePh": "e.g. Iparragirre",
      "res.email": "Email Address (*):",
      "res.emailPh": "ane@example.com",
      "res.phone": "Phone:",
      "res.notes": "Notes or Allergies:",
      "res.notesPh": "High chair, celebration, gluten intolerance...",
      "res.submit": "Confirm Reservation",
      "res.rulesTitle": "Dining Rules & Seating Hours",
      "res.rulesIntro": "To ensure the finest dining service and prevent food waste, each table is managed in dedicated seating shifts:",
      "res.shiftLabel.b1": "Lunch 1:",
      "res.shiftLabel.b2": "Lunch 2:",
      "res.shiftLabel.a1": "Dinner 1:",
      "res.shiftLabel.a2": "Dinner 2:",
      "res.importantPrefix": "Important:",
      "res.importantBody": "If multiple simultaneous bookings arrive for the same table and shift, our system guarantees priority to the first request (transactional 409 Conflict handling).",

      "rev.title": "Guest Reviews",
      "rev.subtitle": "Experiences and feedback shared by our guests",
      "rev.countSuffix": "guest reviews",
      "rev.latestTitle": "Recent Reviews",
      "rev.empty": "No reviews yet. Be the first to share your experience!",
      "rev.verified": "Verified",
      "rev.formTitle": "Leave Your Review",
      "rev.ticket": "Receipt Code (*):",
      "rev.ticketPh": "e.g. TK-20261214-0001 (printed on your receipt)",
      "rev.email": "Email Address (*):",
      "rev.emailPh": "your.email@example.com",
      "rev.name": "Name:",
      "rev.namePh": "Your name",
      "rev.rating": "Rating (*):",
      "rev.r5": "★★★★★ - Excellent (5/5)",
      "rev.r4": "★★★★☆ - Very good (4/5)",
      "rev.r3": "★★★☆☆ - Good (3/5)",
      "rev.r2": "★★☆☆☆ - Fair (2/5)",
      "rev.r1": "★☆☆☆☆ - Poor (1/5)",
      "rev.r0": "☆☆☆☆☆ - Very poor (0/5)",
      "rev.comment": "Comment:",
      "rev.commentPh": "How was your dining experience?",
      "rev.submit": "Submit Review",

      "contact.title": "Location & Contact",
      "contact.subtitle": "We await you at Goierri Innovation Hub · Enjoy the Osteria & Grill experience",
      "contact.addressTitle": "Address",
      "contact.addressText": "Arranomendia Kalea 5 (Goierri Innovation Hub), 20240 Ordizia, Gipuzkoa",
      "contact.mapTitle": "T1 Jatetxea · Goierri Innovation Hub",
      "contact.phoneTitle": "Phone",
      "contact.emailTitle": "Email",
      "contact.hoursTitle": "Opening Hours",
      "contact.hoursLine1": "Wednesday to Sunday: 13:00 - 16:30 | 20:30 - 00:00",
      "contact.hoursLine2": "(Closed Monday and Tuesday)",
      "contact.openDirections": "Get Directions (Google Maps)",

      "footer.brandTitle": "T1 Jatetxea · Osteria & Grill",
      "footer.slogan": "Two traditions, one craft — The Basque Country and Italy in one kitchen.",
      "footer.rights": "All rights reserved.",
    },

    it: {
      "page.title": "T1 Jatetxea · Osteria e Griglia | Gastronomia Italo-Basca",
      "brand.subtitle": "OSTERIA E GRIGLIA · ITALO-BASCA",
      "nav.menu": "Menù",
      "nav.reserve": "Prenotazioni",
      "nav.reviews": "Recensioni",
      "nav.contact": "Contatti",
      "settings.aria": "Impostazioni",
      "lang.aria": "Seleziona lingua",
      "theme.dark": "Modalità Scura",
      "theme.light": "Modalità Chiara",

      "hero.tag": "Due tradizioni, un'unica maestria",
      "hero.titleMain": "T1 Jatetxea",
      "hero.titleSub": "Osteria e Griglia",
      "hero.desc": "Unendo la forza delle braci della griglia basca al forno a legna toscano.",
      "hero.btnReserve": "Prenota un Tavolo",
      "hero.btnMenu": "Scopri il Menù",

      "menu.title": "Il Nostro Menù",
      "menu.subtitle": "Preparato con materie prime d'eccellenza di entrambi i mondi: carni e pesci alla griglia basca, pasta fresca artigianale e vini selezionati",
      "menu.totalSuffix": "proposte",
      "menu.empty": "Nessun piatto disponibile o API REST non attiva.",
      "menu.soldOut": "Esaurito",
      "menu.allergensLabel": "Allergeni",
      "menu.ingredientsLabel": "Ingredienti:",
      "menu.allergenReg": "Regolamento UE 1169/2011",
      "menu.minUnit": "min",

      "cat.Guztiak": "Tutti",
      "cat.Sarrerakoa": "Antipasti",
      "cat.Lehena": "Primi Piatti",
      "cat.Pastak": "Pasta Fresca",
      "cat.Bigarrena": "Secondi Piatti",
      "cat.Postrea": "Dolci",
      "cat.Edaria": "Bevande",
      "cat.EdariGuztiak": "Tutte le Bevande",
      "cat.Urak": "Acque",
      "cat.Freskagarriak": "Bibite",
      "cat.Garagardoak": "Birre",
      "cat.Sagardoak": "Sidri",
      "cat.Ardoak": "Vini",
      "cat.Kafeak": "Caffè",
      "cat.Infusioak": "Infusi e Tè",
      "cat.Likoreak": "Liquori",
      "cat.Konbinatuak": "Long Drink",
      "cat.Koktailak": "Cocktail",

      "res.title": "Prenotazione Tavolo",
      "res.subtitle": "Scegli data, turno e tavolo con conferma immediata",
      "res.formTitle": "Dati della Prenotazione",
      "res.date": "Data (*):",
      "res.shift": "Turno (*):",
      "res.shift.b1": "Pranzo 1 (13:00 - 14:30)",
      "res.shift.b2": "Pranzo 2 (14:45 - 16:30)",
      "res.shift.a1": "Cena 1 (20:30 - 22:00)",
      "res.shift.a2": "Cena 2 (22:15 - 00:00)",
      "res.guests": "Ospiti (*):",
      "res.table": "Tavolo (*):",
      "res.tablePlaceholder": "-- Seleziona un tavolo --",
      "res.firstName": "Nome (*):",
      "res.firstNamePh": "Es. Ane",
      "res.lastName": "Cognome:",
      "res.lastNamePh": "Es. Iparragirre",
      "res.email": "Indirizzo e-mail (*):",
      "res.emailPh": "ane@esempio.it",
      "res.phone": "Telefono:",
      "res.notes": "Note o Allergie:",
      "res.notesPh": "Seggiolone, celebrazione, intolleranza al glutine...",
      "res.submit": "Conferma Prenotazione",
      "res.rulesTitle": "Regole della Sala e Orari",
      "res.rulesIntro": "Per organizzare al meglio il servizio ed evitare sprechi alimentari, ogni tavolo è gestito su turni dedicati:",
      "res.shiftLabel.b1": "Pranzo 1:",
      "res.shiftLabel.b2": "Pranzo 2:",
      "res.shiftLabel.a1": "Cena 1:",
      "res.shiftLabel.a2": "Cena 2:",
      "res.importantPrefix": "Importante:",
      "res.importantBody": "In caso di richieste simultanee per lo stesso tavolo e turno, il sistema darà priorità alla prima prenotazione (gestione transazionale 409 Conflict).",

      "rev.title": "Recensioni degli Ospiti",
      "rev.subtitle": "Esperienze e opinioni condivise dai nostri clienti",
      "rev.countSuffix": "valutazioni dei clienti",
      "rev.latestTitle": "Ultime Recensioni",
      "rev.empty": "Non ci sono ancora recensioni. Sii il primo a condividere la tua esperienza!",
      "rev.verified": "Verificata",
      "rev.formTitle": "Lascia la Tua Recensione",
      "rev.ticket": "Codice scontrino (*):",
      "rev.ticketPh": "Es. TK-20261214-0001 (indicato sullo scontrino)",
      "rev.email": "Indirizzo e-mail (*):",
      "rev.emailPh": "tua.email@esempio.it",
      "rev.name": "Nome:",
      "rev.namePh": "Il tuo nome",
      "rev.rating": "Valutazione (*):",
      "rev.r5": "★★★★★ - Eccellente (5/5)",
      "rev.r4": "★★★★☆ - Molto buono (4/5)",
      "rev.r3": "★★★☆☆ - Buono (3/5)",
      "rev.r2": "★★☆☆☆ - Migliorabile (2/5)",
      "rev.r1": "★☆☆☆☆ - Scarso (1/5)",
      "rev.r0": "☆☆☆☆☆ - Pessimo (0/5)",
      "rev.comment": "Commento:",
      "rev.commentPh": "Com'è stata la tua esperienza?",
      "rev.submit": "Invia Recensione",

      "contact.title": "Dove Siamo e Contatti",
      "contact.subtitle": "Ti aspettiamo al Polo dell'Innovazione Goierri · Vivi l'esperienza Osteria e Griglia",
      "contact.addressTitle": "Indirizzo",
      "contact.addressText": "Arranomendia Kalea 5 (Polo dell'Innovazione Goierri), 20240 Ordizia, Gipuzkoa",
      "contact.mapTitle": "T1 Jatetxea · Polo dell'Innovazione Goierri",
      "contact.phoneTitle": "Telefono",
      "contact.emailTitle": "E-mail",
      "contact.hoursTitle": "Orari di Apertura",
      "contact.hoursLine1": "Mercoledì - Domenica: 13:00 - 16:30 | 20:30 - 00:00",
      "contact.hoursLine2": "(Chiuso lunedì e martedì)",
      "contact.openDirections": "Indicazioni (Google Maps)",

      "footer.brandTitle": "T1 Jatetxea · Osteria e Griglia",
      "footer.slogan": "Due tradizioni, un'unica maestria — Paesi Baschi e Italia nella stessa cucina.",
      "footer.rights": "Tutti i diritti riservati.",
    },

    zh: {
      "page.title": "T1 Jatetxea · 意式酒馆与巴斯克炭烤餐厅",
      "brand.subtitle": "意式酒馆与炭烤 · 巴斯克与意大利风味",
      "nav.menu": "菜单",
      "nav.reserve": "预订",
      "nav.reviews": "评价",
      "nav.contact": "联系我们",
      "settings.aria": "设置",
      "lang.aria": "选择语言",
      "theme.dark": "深色模式",
      "theme.light": "浅色模式",

      "hero.tag": "双重传统，匠心合一",
      "hero.titleMain": "T1 Jatetxea",
      "hero.titleSub": "意式酒馆与炭烤",
      "hero.desc": "融合巴斯克炭火炙烤的醇厚风味与托斯卡纳柴火烤炉的经典技艺。",
      "hero.btnReserve": "预订餐桌",
      "hero.btnMenu": "浏览菜单",

      "menu.title": "精选菜单",
      "menu.subtitle": "严选两地优质食材匠心烹制：巴斯克炭烤肉类与海鲜、意式手工鲜面及精选佳酿",
      "menu.totalSuffix": "道甄选",
      "menu.empty": "暂无可用菜品，或 REST API 服务当前离线。",
      "menu.soldOut": "已售罄",
      "menu.allergensLabel": "过敏原",
      "menu.ingredientsLabel": "配料：",
      "menu.allergenReg": "欧盟 1169/2011 法规",
      "menu.minUnit": "分钟",

      "cat.Guztiak": "全部",
      "cat.Sarrerakoa": "前菜",
      "cat.Lehena": "头盘",
      "cat.Pastak": "手工意面",
      "cat.Bigarrena": "主菜",
      "cat.Postrea": "甜点",
      "cat.Edaria": "饮品",
      "cat.EdariGuztiak": "全部饮品",
      "cat.Urak": "矿泉水",
      "cat.Freskagarriak": "软饮",
      "cat.Garagardoak": "啤酒",
      "cat.Sagardoak": "苹果酒",
      "cat.Ardoak": "葡萄酒",
      "cat.Kafeak": "咖啡",
      "cat.Infusioak": "花草茶",
      "cat.Likoreak": "利口酒",
      "cat.Konbinatuak": "调制酒",
      "cat.Koktailak": "鸡尾酒",

      "res.title": "餐桌预订",
      "res.subtitle": "选择日期、用餐时段与餐桌，即时确认预订",
      "res.formTitle": "预订信息",
      "res.date": "日期 (*)：",
      "res.shift": "用餐时段 (*)：",
      "res.shift.b1": "午餐第一轮 (13:00 - 14:30)",
      "res.shift.b2": "午餐第二轮 (14:45 - 16:30)",
      "res.shift.a1": "晚餐第一轮 (20:30 - 22:00)",
      "res.shift.a2": "晚餐第二轮 (22:15 - 00:00)",
      "res.guests": "用餐人数 (*)：",
      "res.table": "餐桌 (*)：",
      "res.tablePlaceholder": "-- 请选择餐桌 --",
      "res.firstName": "名字 (*)：",
      "res.firstNamePh": "例如：Ane",
      "res.lastName": "姓氏：",
      "res.lastNamePh": "例如：Iparragirre",
      "res.email": "电子邮箱 (*)：",
      "res.emailPh": "ane@example.com",
      "res.phone": "联系电话：",
      "res.notes": "备注或过敏信息：",
      "res.notesPh": "儿童座椅、生日庆祝、麸质过敏等...",
      "res.submit": "确认预订",
      "res.rulesTitle": "用餐规则与营业时段",
      "res.rulesIntro": "为提供最佳用餐体验并减少食物浪费，每张餐桌均按固定时段安排：",
      "res.shiftLabel.b1": "午餐第一轮：",
      "res.shiftLabel.b2": "午餐第二轮：",
      "res.shiftLabel.a1": "晚餐第一轮：",
      "res.shiftLabel.a2": "晚餐第二轮：",
      "res.importantPrefix": "温馨提示：",
      "res.importantBody": "若同一餐桌与时段同时收到多份预订请求，系统将优先确认首位提交的订单（409 Conflict 事务保护）。",

      "rev.title": "顾客评价",
      "rev.subtitle": "来自食客的真实用餐体验与口碑分享",
      "rev.countSuffix": "条顾客评价",
      "rev.latestTitle": "最新评价",
      "rev.empty": "暂无评价，欢迎成为第一位分享体验的顾客！",
      "rev.verified": "已核实消费",
      "rev.formTitle": "发表您的评价",
      "rev.ticket": "小票编号 (*)：",
      "rev.ticketPh": "例如：TK-20261214-0001（印于结账小票上）",
      "rev.email": "电子邮箱 (*)：",
      "rev.emailPh": "your.email@example.com",
      "rev.name": "姓名：",
      "rev.namePh": "您的称呼",
      "rev.rating": "评分 (*)：",
      "rev.r5": "★★★★★ - 极佳 (5/5)",
      "rev.r4": "★★★★☆ - 很好 (4/5)",
      "rev.r3": "★★★☆☆ - 良好 (3/5)",
      "rev.r2": "★★☆☆☆ - 有待改进 (2/5)",
      "rev.r1": "★☆☆☆☆ - 较差 (1/5)",
      "rev.r0": "☆☆☆☆☆ - 非常差 (0/5)",
      "rev.comment": "评价内容：",
      "rev.commentPh": "请分享您的用餐感受...",
      "rev.submit": "提交评价",

      "contact.title": "地址与联系方式",
      "contact.subtitle": "我们在戈耶里创新中心恭候您的光临 · 畅享意式酒馆与巴斯克炭烤之旅",
      "contact.addressTitle": "餐厅地址",
      "contact.addressText": "Arranomendia Kalea 5 (Goierri Berrikuntza Gunea), 20240 Ordizia, Gipuzkoa",
      "contact.mapTitle": "T1 Jatetxea · 戈耶里创新中心",
      "contact.phoneTitle": "联系电话",
      "contact.emailTitle": "电子邮箱",
      "contact.hoursTitle": "营业时间",
      "contact.hoursLine1": "周三至周日：13:00 - 16:30 | 20:30 - 00:00",
      "contact.hoursLine2": "（周一、周二休息）",
      "contact.openDirections": "导航路线 (Google Maps)",

      "footer.brandTitle": "T1 Jatetxea · 意式酒馆与炭烤",
      "footer.slogan": "双重传统，匠心合一 —— 巴斯克与意大利美食共聚一堂。",
      "footer.rights": "保留所有权利。",
    },
  };

  // EB 1169/2011 Alergenoen izen eta azalpen zehatzak 5 hizkuntzatan
  const ALLERGEN_INFO = {
    gluten: {
      eu: { name: "Glutena", desc: "Glutena duten zerealak ditu (garia, zekalea, garagarra, oloa) edo horien eratorriak." },
      es: { name: "Gluten", desc: "Contiene cereales con gluten (trigo, centeno, cebada, avena) o derivados." },
      en: { name: "Gluten", desc: "Contains cereals with gluten (wheat, rye, barley, oats) or derived products." },
      it: { name: "Glutine", desc: "Contiene cereali con glutine (grano, segale, orzo, avena) o derivati." },
      zh: { name: "麸质", desc: "含有含麸质谷物（小麦、黑麦、大麦、燕麦）及其衍生物。" },
    },
    crustaceans: {
      eu: { name: "Krustazeoak", desc: "Krustazeoak eta krustazeoetan oinarritutako produktuak ditu (txangurroa, ganbak, otarraina...)." },
      es: { name: "Crustáceos", desc: "Contiene crustáceos y productos a base de crustáceos (txangurro, gambas, bogavante...)." },
      en: { name: "Crustaceans", desc: "Contains crustaceans and crustacean-based products (crab, prawns, lobster...)." },
      it: { name: "Crostacei", desc: "Contiene crostacei e prodotti a base di crostacei (granchio, gamberi, astice...)." },
      zh: { name: "甲壳类", desc: "含有甲壳类动物及其制品（螃蟹、虾、龙虾等）。" },
    },
    eggs: {
      eu: { name: "Arrautzak", desc: "Arrautza eta arrautza-eratorriak ditu (saltsak, oreak, gozogintza...)." },
      es: { name: "Huevos", desc: "Contiene huevo y ovoproductos derivados (salsas, masas, repostería...)." },
      en: { name: "Eggs", desc: "Contains eggs and egg-based products (sauces, doughs, pastries...)." },
      it: { name: "Uova", desc: "Contiene uova e prodotti a base di uova (salse, impasti, pasticceria...)." },
      zh: { name: "蛋类", desc: "含有鸡蛋及蛋制品（酱汁、面团、烘焙甜点等）。" },
    },
    fish: {
      eu: { name: "Arraina", desc: "Arraina edo arrain-salda/eratorriak ditu (bakailaoa, legatza, antxoak...)." },
      es: { name: "Pescado", desc: "Contiene pescado o derivados/fumets de pescado (bacalao, merluza, anchoas...)." },
      en: { name: "Fish", desc: "Contains fish or fish-based broths and derivatives (cod, hake, anchovies...)." },
      it: { name: "Pesce", desc: "Contiene pesce o derivati/brodi di pesce (baccalà, nasello, acciughe...)." },
      zh: { name: "鱼类", desc: "含有鱼类或鱼类高汤及衍生物（鳕鱼、无须鳕、凤尾鱼等）。" },
    },
    peanuts: {
      eu: { name: "Kakahueteak", desc: "Kakahueteak eta kakahuete-eratorriak ditu." },
      es: { name: "Cacahuetes", desc: "Contiene cacahuetes y productos elaborados con cacahuetes." },
      en: { name: "Peanuts", desc: "Contains peanuts and peanut-based products." },
      it: { name: "Arachidi", desc: "Contiene arachidi e prodotti a base di arachidi." },
      zh: { name: "花生", desc: "含有花生及花生制品。" },
    },
    soy: {
      eu: { name: "Soja", desc: "Soja eta sojan oinarritutako produktuak ditu." },
      es: { name: "Soja", desc: "Contiene soja y productos a base de soja." },
      en: { name: "Soybeans", desc: "Contains soybeans and soy-based products." },
      it: { name: "Soia", desc: "Contiene soia e prodotti a base di soia." },
      zh: { name: "大豆", desc: "含有大豆及大豆制品。" },
    },
    dairy: {
      eu: { name: "Laktosa / Esnekiak", desc: "Esnea eta bere eratorriak ditu (gazta, gurina, esnegaina, mamia...)." },
      es: { name: "Lácteos / Lactosa", desc: "Contiene leche y derivados lácteos (queso, mantequilla, nata, cuajada...)." },
      en: { name: "Dairy / Lactose", desc: "Contains milk and dairy derivatives (cheese, butter, cream, curd...)." },
      it: { name: "Latte / Lattosio", desc: "Contiene latte e derivati lattiero-caseari (formaggio, burro, panna...)." },
      zh: { name: "乳制品 / 乳糖", desc: "含有牛奶及乳制品（奶酪、黄油、奶油、凝乳等）。" },
    },
    nuts: {
      eu: { name: "Fruitu lehorrak", desc: "Oskoldun fruituak ditu (intxaurrak, almendrak, hurrak, pistatxoak...)." },
      es: { name: "Frutos de cáscara", desc: "Contiene frutos de cáscara (nueces, almendras, avellanas, pistachos...)." },
      en: { name: "Tree Nuts", desc: "Contains tree nuts (walnuts, almonds, hazelnuts, pistachios...)." },
      it: { name: "Frutta a guscio", desc: "Contiene frutta a guscio (noci, mandorle, nocciole, pistacchi...)." },
      zh: { name: "坚果", desc: "含有树坚果类成分（核桃、杏仁、榛子、开心果等）。" },
    },
    celery: {
      eu: { name: "Apioa", desc: "Apioa eta apio-eratorriak ditu (saldak, gisatuak...)." },
      es: { name: "Apio", desc: "Contiene apio y productos derivados (caldos, fondos, guisos...)." },
      en: { name: "Celery", desc: "Contains celery and celery-derived ingredients (stocks, stews...)." },
      it: { name: "Sedano", desc: "Contiene sedano e prodotti a base di sedano (brodi, soffritti...)." },
      zh: { name: "芹菜", desc: "含有芹菜及其衍生物（高汤、炖菜等）。" },
    },
    mustard: {
      eu: { name: "Mostaza / Ziapea", desc: "Mostaza haziak eta mostaza-saltsak ditu." },
      es: { name: "Mostaza", desc: "Contiene semillas de mostaza y productos derivados." },
      en: { name: "Mustard", desc: "Contains mustard seeds and mustard-based products." },
      it: { name: "Senape", desc: "Contiene semi di senape e prodotti a base di senape." },
      zh: { name: "芥末", desc: "含有芥菜籽及芥末制品。" },
    },
    sesame: {
      eu: { name: "Sesamoa", desc: "Sesamo-haziak eta sesamo-olio edo eratorriak ditu." },
      es: { name: "Sésamo", desc: "Contiene granos de sésamo y derivados." },
      en: { name: "Sesame", desc: "Contains sesame seeds and sesame-based products." },
      it: { name: "Sesamo", desc: "Contiene semi di sesamo e prodotti derivati." },
      zh: { name: "芝麻", desc: "含有芝麻及芝麻制品。" },
    },
    sulfites: {
      eu: { name: "Sulfitoak (SO₂)", desc: "Sufre dioxidoa eta sulfitoak ditu (>10 mg/kg edo l, ardoetan, sagardoetan eta ozpinetan ohikoa)." },
      es: { name: "Sulfitos (SO₂)", desc: "Contiene dióxido de azufre y sulfitos (>10 mg/kg o l, habitual en vinos, sidras y vinagres)." },
      en: { name: "Sulfites (SO₂)", desc: "Contains sulphur dioxide and sulphites (>10 mg/kg or l, common in wines, ciders & vinegars)." },
      it: { name: "Solfiti (SO₂)", desc: "Contiene anidride solforosa e solfiti (>10 mg/kg o l, presenti in vini, sidri e aceti)." },
      zh: { name: "亚硫酸盐 (SO₂)", desc: "含有二氧化硫及亚硫酸盐（>10 mg/kg 或升，常见于葡萄酒、苹果酒和醋中）。" },
    },
    mollusks: {
      eu: { name: "Moluskuak", desc: "Moluskuak eta horien eratorriak ditu (txipiroiak, muskuiluak, txirlak, olagarroa...)." },
      es: { name: "Moluscos", desc: "Contiene moluscos y productos derivados (chipirones, mejillones, almejas, pulpo...)." },
      en: { name: "Molluscs", desc: "Contains molluscs and derived products (squid, mussels, clams, octopus...)." },
      it: { name: "Molluschi", desc: "Contiene molluschi e prodotti a base di molluschi (calamari, cozze, vongole, polpo...)." },
      zh: { name: "软体动物", desc: "含有软体动物及其制品（鱿鱼、贻贝、蛤蜊、章鱼等）。" },
    },
    lupin: {
      eu: { name: "Lupinua", desc: "Lupinua (eskuzuria) eta bere eratorriak ditu." },
      es: { name: "Altramuces", desc: "Contiene altramuces y productos a base de altramuces." },
      en: { name: "Lupin", desc: "Contains lupin and lupin-based products." },
      it: { name: "Lupini", desc: "Contiene lupini e prodotti a base di lupini." },
      zh: { name: "羽扇豆", desc: "含有羽扇豆及其制品。" },
    },
  };

  function getSavedLang() {
    const saved = (localStorage.getItem("t1_web_lang") || "eu").toLowerCase();
    return SUPPORTED_LANGS.includes(saved) ? saved : "eu";
  }

  function t(key, lang) {
    const active = lang || window.T1_CURRENT_LANG || getSavedLang();
    return (TRANSLATIONS[active] && TRANSLATIONS[active][key]) || TRANSLATIONS.eu[key] || key;
  }

  function getAllergenInfo(canonicalKey, lang) {
    const active = lang || window.T1_CURRENT_LANG || getSavedLang();
    const entry = ALLERGEN_INFO[canonicalKey];
    if (!entry) return null;
    return entry[active] || entry.eu;
  }

  function applyTranslations(lang) {
    const active = SUPPORTED_LANGS.includes(lang) ? lang : "eu";
    window.T1_CURRENT_LANG = active;
    localStorage.setItem("t1_web_lang", active);

    const meta = LANG_META[active];
    document.documentElement.lang = meta.htmlLang;
    document.title = t("page.title", active);

    // 1. data-i18n (textContent)
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      const key = el.getAttribute("data-i18n");
      const val = t(key, active);
      if (val !== key) el.textContent = val;
    });

    // 2. data-i18n-placeholder
    document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
      const key = el.getAttribute("data-i18n-placeholder");
      const val = t(key, active);
      if (val !== key) el.setAttribute("placeholder", val);
    });

    // 3. data-i18n-aria
    document.querySelectorAll("[data-i18n-aria]").forEach((el) => {
      const key = el.getAttribute("data-i18n-aria");
      const val = t(key, active);
      if (val !== key) {
        el.setAttribute("aria-label", val);
        el.setAttribute("title", val);
      }
    });

    // 4. Kategoria etiketak plater txarteletan
    document.querySelectorAll(".kategoria-tag[data-kat-raw]").forEach((el) => {
      const raw = el.getAttribute("data-kat-raw");
      const translated = t("cat." + raw, active);
      el.textContent = translated !== "cat." + raw ? translated : raw;
    });

    // 4b. Plater eta edarien izenak, deskribapenak eta denbora itzuli
    const menuDict = window.T1_MENU_TRANSLATIONS || {};
    const minUnit = t("menu.minUnit", active);
    document.querySelectorAll(".plater-card[data-platera-id]").forEach((card) => {
      const id = card.getAttribute("data-platera-id");
      const entry = menuDict[id] && menuDict[id][active];
      const nameEl = card.querySelector(".plater-izena");
      const descEl = card.querySelector(".plater-deskribapena");
      if (nameEl) {
        if (!nameEl.dataset.origName) nameEl.dataset.origName = nameEl.textContent;
        nameEl.textContent = active === "eu" ? nameEl.dataset.origName : ((entry && entry.name) || nameEl.dataset.origName);
      }
      if (descEl) {
        if (!descEl.dataset.origDesc) descEl.dataset.origDesc = descEl.textContent;
        descEl.textContent = active === "eu" ? descEl.dataset.origDesc : ((entry && entry.desc) || descEl.dataset.origDesc);
      }
      const timeEl = card.querySelector(".prestatze-denbora[data-min]");
      if (timeEl) {
        timeEl.textContent = `${timeEl.getAttribute("data-min")} ${minUnit}`;
      }
    });

    // 4c. Erreserba mahai-zerrendako kokapena eta mahaikide etiketa itzuli
    const locMap = {
      Jantokia: { eu: "Jantokia", es: "Comedor", en: "Dining Room", it: "Sala", zh: "主餐厅" },
      Terraza: { eu: "Terraza", es: "Terraza", en: "Terrace", it: "Terrazza", zh: "露台" },
      Barra: { eu: "Barra", es: "Barra", en: "Bar", it: "Bancone", zh: "吧台" },
      Pribatua: { eu: "Pribatua", es: "Privado", en: "Private Room", it: "Sala Privata", zh: "包间" },
    };
    const guestUnit = { eu: "p.", es: "pers.", en: "guests", it: "osp.", zh: "人" }[active] || "p.";
    document.querySelectorAll("#erreserba-mahaia option[data-zenb]").forEach((opt) => {
      const z = opt.getAttribute("data-zenb");
      const cap = opt.getAttribute("data-edukiera");
      const rawLoc = opt.getAttribute("data-kokapena") || "Jantokia";
      const locTr = (locMap[rawLoc] && locMap[rawLoc][active]) || rawLoc;
      opt.textContent = `M${z} (${cap} ${guestUnit} · ${locTr})`;
    });

    // 5. Gaia botoiaren testua eguneratu
    const themeBtn = document.getElementById("webThemeBtn");
    if (themeBtn) {
      const curTheme = document.documentElement.getAttribute("data-theme") || "light";
      themeBtn.textContent = curTheme === "dark" ? t("theme.light", active) : t("theme.dark", active);
    }

    // 6. Hizkuntza botoia, bandera eta menu aktiboa eguneratu
    const codeBadge = document.getElementById("currentLangCode");
    if (codeBadge) codeBadge.textContent = meta.code;
    const flagImg = document.getElementById("currentLangFlag");
    if (flagImg && meta.flag) flagImg.src = meta.flag;
    document.querySelectorAll(".lang-option").forEach((btn) => {
      const isSelected = btn.getAttribute("data-lang") === active;
      btn.classList.toggle("active", isSelected);
      btn.setAttribute("aria-checked", isSelected ? "true" : "false");
    });

    // 7. Alergenoen tooltipak hizkuntza berrian berritu
    const kartaContainer = document.getElementById("platerak-zerrenda");
    if (kartaContainer && typeof erakutsiAlergenoIkurrak === "function") {
      erakutsiAlergenoIkurrak(kartaContainer);
    }
  }

  window.T1_I18N = {
    t,
    getAllergenInfo,
    applyTranslations,
    getSavedLang,
    LANG_META,
  };

  window.setWebLanguage = function (lang) {
    applyTranslations(lang);
    const menu = document.querySelector(".lang-menu");
    if (menu) menu.open = false;
  };

  document.addEventListener("DOMContentLoaded", () => {
    const langMenu = document.querySelector(".lang-menu");
    if (langMenu) {
      document.addEventListener("click", (ev) => {
        if (!langMenu.contains(ev.target)) langMenu.open = false;
      });
      document.addEventListener("keydown", (ev) => {
        if (ev.key === "Escape" && langMenu.open) {
          langMenu.open = false;
          langMenu.querySelector("summary")?.focus();
        }
      });
    }
    applyTranslations(getSavedLang());
  });
})();
