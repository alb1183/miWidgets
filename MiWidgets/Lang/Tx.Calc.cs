namespace MiWidgets;

// Translations: (Spanish key, English, French). See Lang\Loc.cs.
static partial class Tx
{
    // Calc\Calculator.cs: results and messages
    static readonly (string Es, string En, string Fr)[] CalcParser =
    {
        ("Cargando el cambio de moneda…", "Loading exchange rates…", "Chargement des taux de change…"),
        ("No tengo el cambio de {0}", "No exchange rate for {0}", "Pas de taux de change pour {0}"),
        ("Una fecha no se convierte", "A date can’t be converted", "Une date ne se convertit pas"),
        ("No se puede pasar {0} a {1}", "Can’t convert {0} to {1}", "Impossible de convertir {0} en {1}"),
        ("No entiendo «{0}»", "I don’t understand “{0}”", "Je ne comprends pas «\u00A0{0}\u00A0»"),
        ("«{0}» no es una fecha", "“{0}” is not a date", "«\u00A0{0}\u00A0» n’est pas une date"),
        ("«{0}» no es un número", "“{0}” is not a number", "«\u00A0{0}\u00A0» n’est pas un nombre"),
        ("Sobra un «)»", "One “)” too many", "Une «\u00A0)\u00A0» en trop"),
        ("¿A qué unidad?", "To which unit?", "Vers quelle unité\u00A0?"),
        ("No conozco la unidad «{0}»", "Unknown unit “{0}”", "Unité inconnue\u00A0: «\u00A0{0}\u00A0»"),
        ("División por cero", "Division by zero", "Division par zéro"),
        ("Una fecha no puede ser negativa", "A date can’t be negative", "Une date ne peut pas être négative"),
        ("Una fecha no se eleva", "A date can’t be raised to a power", "Une date ne s’élève pas à une puissance"),
        ("Falta un «)»", "Missing “)”", "Il manque une «\u00A0)\u00A0»"),
        ("Todavía no hay resultado anterior", "No previous result yet", "Pas encore de résultat précédent"),
        ("Escribe {0}(…)", "Type {0}(…)", "Écrivez {0}(…)"),
        ("Falta el número antes de «{0}»", "Missing the number before “{0}”", "Il manque le nombre avant «\u00A0{0}\u00A0»"),
        ("No conozco «{0}»", "Unknown word “{0}”", "Mot inconnu\u00A0: «\u00A0{0}\u00A0»"),
        ("Después de «{0}» va una fecha", "A date goes after “{0}”", "Il faut une date après «\u00A0{0}\u00A0»"),
        ("Escribe: días entre 1/1 y 15/3", "Type: days between 1/1 and 12/12", "Écrivez\u00A0: jours entre 1/1 et 15/3"),
        ("Falta la segunda fecha", "The second date is missing", "Il manque la seconde date"),
        ("Aquí no va una fecha", "A date doesn’t go here", "Pas de date ici"),
        ("Dos fechas no se suman", "Two dates can’t be added", "Deux dates ne s’additionnent pas"),
        ("No se puede restar una fecha a un número", "Can’t subtract a date from a number", "Impossible de soustraire une date d’un nombre"),
        ("No se puede sumar {0} y {1}", "Can’t add {0} and {1}", "Impossible d’additionner {0} et {1}"),
        ("A una fecha no se le suman {0}", "Can’t add {0} to a date", "On n’ajoute pas des {0} à une date"),
        ("Una fecha no se multiplica", "A date can’t be multiplied", "Une date ne se multiplie pas"),
        ("No sé multiplicar dos unidades", "Can’t multiply two units", "Impossible de multiplier deux unités"),
        ("Una fecha no se divide", "A date can’t be divided", "Une date ne se divise pas"),
        ("No sé dividir esas unidades", "Can’t divide those units", "Impossible de diviser ces unités"),
        ("No sé dividir entre {0}", "Can’t divide by {0}", "Impossible de diviser par {0}"),
        ("No es un número", "Not a number", "Ce n’est pas un nombre"),
        ("Demasiado grande", "Too large", "Trop grand"),
        ("dddd, d 'de' MMMM 'de' yyyy", "dddd, MMMM d, yyyy", "dddd d MMMM yyyy"),
        ("dddd, d 'de' MMMM 'de' yyyy, HH:mm", "dddd, MMMM d, yyyy, HH:mm", "dddd d MMMM yyyy, HH:mm"),
    };

    // Calc\Calculator.cs: unit names shown in results (symbols like "GB" become "Go" in French)
    static readonly (string Es, string En, string Fr)[] CalcUnits =
    {
        ("millas", "miles", "miles"),
        ("milla", "mile", "mile"),
        ("millas náuticas", "nautical miles", "milles marins"),
        ("milla náutica", "nautical mile", "mille marin"),
        ("días", "days", "jours"),
        ("día", "day", "jour"),
        ("semanas", "weeks", "semaines"),
        ("semana", "week", "semaine"),
        ("meses", "months", "mois"),
        ("mes", "month", "mois"),
        ("años", "years", "ans"),
        ("año", "year", "an"),
        ("nudos", "knots", "nœuds"),
        ("nudo", "knot", "nœud"),
        ("bytes", "bytes", "octets"),
        ("byte", "byte", "octet"),
        ("B", "B", "o"),
        ("KB", "KB", "Ko"),
        ("MB", "MB", "Mo"),
        ("GB", "GB", "Go"),
        ("TB", "TB", "To"),
        ("PB", "PB", "Po"),
    };

    // Widgets\CalculatorWidget.cs
    static readonly (string Es, string En, string Fr)[] CalcWidget =
    {
        ("Calculadora", "Calculator", "Calculatrice"),
        ("Escribe la operación entera. También convierte unidades, monedas y fechas.", "Type the whole calculation. It also converts units, currencies and dates.", "Tapez le calcul entier. Convertit aussi unités, devises et dates."),
        ("CALCULADORA", "CALCULATOR", "CALCULATRICE"),
        ("Escribe una operación…", "Type a calculation…", "Tapez un calcul…"),
        ("Clic para copiar {0}", "Click to copy {0}", "Cliquer pour copier {0}"),
        ("Cambio del BCE del {0}", "ECB rate of {0}", "Taux de la BCE du {0}"),
        ("No se ha podido cargar el cambio de moneda (¿sin conexión?)", "Couldn’t load exchange rates (offline?)", "Impossible de charger les taux de change (hors ligne\u00A0?)"),
        ("Copiado: {0}", "Copied: {0}", "Copié\u00A0: {0}"),
        ("Volver a esta operación", "Back to this calculation", "Revenir à ce calcul"),
        ("Copiar {0}", "Copy {0}", "Copier {0}"),
        ("Mostrar el teclado", "Show keypad", "Afficher le pavé"),
        ("Ejemplos…", "Examples…", "Exemples…"),
        ("Borrar el historial", "Clear history", "Effacer l’historique"),
        ("Ejemplos de la calculadora", "Calculator examples", "Exemples de la calculatrice"),
        ("punto de miles y coma decimal", "comma for thousands, point for decimals", "espace pour les milliers, virgule décimale"),
        ("quitar o sumar un porcentaje", "take off or add a percentage", "retirer ou ajouter un pourcentage"),
        ("paréntesis, potencias y funciones", "brackets, powers and functions", "parenthèses, puissances et fonctions"),
        ("el último resultado", "the last result", "le dernier résultat"),
        ("datos (B bytes, b bits)", "data (B bytes, b bits)", "données (o octets, b bits)"),
        ("temperatura, longitud, peso, volumen…", "temperature, length, weight, volume…", "température, longueur, poids, volume…"),
        ("tiempo", "time", "durée"),
        ("monedas, con el cambio del BCE", "currencies, at the ECB rate", "devises, au taux de la BCE"),
        ("fechas", "dates", "dates"),
        ("días que faltan o que han pasado", "days left or days gone by", "jours restants ou écoulés"),
        ("diferencia entre fechas", "difference between dates", "écart entre deux dates"),
        ("Enter guarda el resultado; ↑ y ↓ recorren el historial; clic en un resultado lo copia.", "Enter keeps the result; ↑ and ↓ go through the history; click a result to copy it.", "Entrée garde le résultat\u00A0; ↑ et ↓ parcourent l’historique\u00A0; un clic sur un résultat le copie."),
        ("Cerrar", "Close", "Fermer"),
    };

    // Widgets\WeatherWidget.cs
    static readonly (string Es, string En, string Fr)[] Weather =
    {
        ("Tiempo", "Weather", "Météo"),
        ("El tiempo de tu ciudad ahora y en las próximas horas (Open-Meteo, sin cuenta).", "The weather in your city now and over the next hours (Open-Meteo, no account).", "La météo de votre ville maintenant et dans les prochaines heures (Open-Meteo, sans compte)."),
        ("TIEMPO", "WEATHER", "MÉTÉO"),
        ("Elige tu ciudad para ver el tiempo.", "Choose your city to see the weather.", "Choisissez votre ville pour voir la météo."),
        ("Elegir ciudad", "Choose city", "Choisir la ville"),
        ("No se pudo leer el tiempo: {0}", "Couldn’t get the weather: {0}", "Impossible de lire la météo\u00A0: {0}"),
        ("Cargando el tiempo…", "Loading the weather…", "Chargement de la météo…"),
        ("Reintentar", "Retry", "Réessayer"),
        ("sin conexión", "offline", "hors ligne"),
        ("Sensación {0}", "Feels like {0}", "Ressenti {0}"),
        ("Viento {0} km/h · {1} %", "Wind {0} km/h · {1}%", "Vent {0} km/h · {1} %"),
        ("Amanece {0}", "Sunrise {0}", "Lever {0}"),
        ("anochece {0}", "sunset {0}", "coucher {0}"),
        ("sin conexión, datos de las {0}", "offline, data from {0}", "hors ligne, données de {0}"),
        ("Ciudad del tiempo", "Weather city", "Ville de la météo"),
        ("Buscar", "Search", "Rechercher"),
        ("Buscando…", "Searching…", "Recherche…"),
        ("No se ha encontrado ninguna ciudad con ese nombre.", "No city found with that name.", "Aucune ville trouvée avec ce nom."),
        ("Elige una:", "Choose one:", "Choisissez-en une\u00A0:"),
        ("No se pudo buscar: {0}", "Couldn’t search: {0}", "Recherche impossible\u00A0: {0}"),
        ("Nombre de la ciudad", "City name", "Nom de la ville"),
        ("Cambiar ciudad…", "Change city…", "Changer de ville…"),
        ("Actualizar ahora", "Refresh now", "Actualiser maintenant"),
    };

    // Widgets\WeatherWidget.cs: WMO weather codes
    static readonly (string Es, string En, string Fr)[] WeatherCodes =
    {
        ("Despejado", "Clear", "Dégagé"),
        ("Casi despejado", "Mostly clear", "Plutôt dégagé"),
        ("Parcialmente nuboso", "Partly cloudy", "Partiellement nuageux"),
        ("Nublado", "Cloudy", "Couvert"),
        ("Niebla", "Fog", "Brouillard"),
        ("Niebla con escarcha", "Freezing fog", "Brouillard givrant"),
        ("Llovizna débil", "Light drizzle", "Bruine légère"),
        ("Llovizna", "Drizzle", "Bruine"),
        ("Llovizna intensa", "Heavy drizzle", "Bruine forte"),
        ("Llovizna helada", "Freezing drizzle", "Bruine verglaçante"),
        ("Lluvia débil", "Light rain", "Pluie faible"),
        ("Lluvia", "Rain", "Pluie"),
        ("Lluvia fuerte", "Heavy rain", "Pluie forte"),
        ("Lluvia helada", "Freezing rain", "Pluie verglaçante"),
        ("Nieve débil", "Light snow", "Neige faible"),
        ("Nieve intensa", "Heavy snow", "Neige forte"),
        ("Granizo fino", "Snow grains", "Neige en grains"),
        ("Chubascos débiles", "Light showers", "Averses faibles"),
        ("Chubascos", "Showers", "Averses"),
        ("Chubascos fuertes", "Heavy showers", "Fortes averses"),
        ("Chubascos de nieve", "Snow showers", "Averses de neige"),
        ("Tormenta", "Thunderstorm", "Orage"),
        ("Tormenta con granizo", "Thunderstorm with hail", "Orage avec grêle"),
    };

    // Widgets\MediaWidget.cs, Media\MediaHub.cs
    static readonly (string Es, string En, string Fr)[] MediaTexts =
    {
        ("Multimedia", "Media", "Multimédia"),
        ("Lo que suena en cualquier app (Spotify, el navegador…), con carátula, progreso y ⏮ ⏯ ⏭.", "What’s playing in any app (Spotify, the browser…), with cover, progress and ⏮ ⏯ ⏭.", "Ce qui joue dans n’importe quelle appli (Spotify, le navigateur…), avec pochette, progression et ⏮ ⏯ ⏭."),
        ("MULTIMEDIA", "MEDIA", "MULTIMÉDIA"),
        ("Sin título", "Untitled", "Sans titre"),
        ("Nada sonando", "Nothing playing", "Rien en lecture"),
        ("Pon música en cualquier app y aparecerá aquí.", "Play music in any app and it will show up here.", "Lancez de la musique dans n’importe quelle appli et elle s’affichera ici."),
        ("Seguir lo que suena", "Follow what’s playing", "Suivre ce qui joue"),
        ("Solo {0}", "Only {0}", "Seulement {0}"),
        ("Mostrar el álbum", "Show album", "Afficher l’album"),
        ("Reproductor multimedia", "Media Player", "Lecteur multimédia"),
    };
}
