namespace MiWidgets;

// Translations: (Spanish key, English, French). See Lang\Loc.cs.
static partial class Tx
{
    static readonly (string Es, string En, string Fr)[] SoundsWindow =
    {
        ("Dispositivo de salida", "Output device", "Périphérique de sortie"),
        ("Volumen general", "Master volume", "Volume général"),
        ("Parar todos los sonidos (Esc)", "Stop all sounds (Esc)", "Arrêter tous les sons (Échap)"),
        ("Parar todo", "Stop all", "Tout arrêter"),
        ("CARPETAS", "FOLDERS", "DOSSIERS"),
        ("Nueva carpeta", "New folder", "Nouveau dossier"),
        ("Renombrar…", "Rename…", "Renommer…"),
        ("Subir", "Move up", "Monter"),
        ("Bajar", "Move down", "Descendre"),
        ("Eliminar carpeta", "Delete folder", "Supprimer le dossier"),
        ("Predeterminado del sistema", "System default", "Par défaut du système"),
        ("No se pudo guardar:\n{0}", "Couldn’t save:\n{0}", "Impossible d’enregistrer\u00A0:\n{0}"),
        ("Nombre de la carpeta:", "Folder name:", "Nom du dossier\u00A0:"),
        ("Ya existe una carpeta con ese nombre.", "A folder with that name already exists.", "Un dossier porte déjà ce nom."),
        ("Renombrar carpeta", "Rename folder", "Renommer le dossier"),
        ("¿Eliminar la carpeta \"{0}\"?", "Delete the folder “{0}”?", "Supprimer le dossier «\u00A0{0}\u00A0»\u00A0?"),
        ("¿Eliminar la carpeta \"{0}\" y sus {1} sonidos?\n(Los archivos de audio no se borran del disco.)",
         "Delete the folder “{0}” and its {1} sounds?\n(The audio files aren’t deleted from disk.)",
         "Supprimer le dossier «\u00A0{0}\u00A0» et ses {1} sons\u00A0?\n(Les fichiers audio ne sont pas effacés du disque.)"),
        ("Eliminar", "Delete", "Supprimer"),
        ("La carpeta \"{0}\" está llena.", "The folder “{0}” is full.", "Le dossier «\u00A0{0}\u00A0» est plein."),
        ("Reproducir", "Play", "Lire"),
        ("Detener", "Stop", "Arrêter"),
        ("Quitar de favoritos", "Remove from favourites", "Retirer des favoris"),
        ("Añadir a favoritos", "Add to favourites", "Ajouter aux favoris"),
        ("Editar…", "Edit…", "Modifier…"),
        ("Abrir ubicación del audio", "Open audio file location", "Ouvrir l’emplacement du fichier"),
        ("Añadir sonido…", "Add sound…", "Ajouter un son…"),
        ("Favorito: sale en el widget del escritorio", "Favourite: shown in the desktop widget", "Favori\u00A0: affiché dans le widget du bureau"),
        ("No se encuentra el archivo de audio", "Audio file not found", "Fichier audio introuvable"),
        ("No caben {0} sonido(s): la carpeta está llena.", "{0} sound(s) didn’t fit: the folder is full.", "{0} son(s) n’ont pas pu être ajoutés\u00A0: le dossier est plein."),
        ("No se puede reproducir", "Can’t play", "Lecture impossible"),
        ("¿Quitar \"{0}\"?\n(El archivo de audio no se borra del disco.)",
         "Remove “{0}”?\n(The audio file isn’t deleted from disk.)",
         "Retirer «\u00A0{0}\u00A0»\u00A0?\n(Le fichier audio n’est pas effacé du disque.)"),
        ("Quitar sonido", "Remove sound", "Retirer le son"),
    };

    static readonly (string Es, string En, string Fr)[] SoundsEdit =
    {
        ("Sonido", "Sound", "Son"),
        ("Clic para elegir imagen (o arrastra una aquí)", "Click to choose an image (or drop one here)", "Cliquez pour choisir une image (ou déposez-en une ici)"),
        ("Elegir icono", "Choose icon", "Choisir l’icône"),
        ("Nombre", "Name", "Nom"),
        ("Archivo de audio", "Audio file", "Fichier audio"),
        ("Probar", "Preview", "Écouter"),
        ("Buscar archivo", "Browse for file", "Parcourir"),
        ("Icono (imagen)", "Icon (image)", "Icône (image)"),
        ("Quitar icono", "Remove icon", "Retirer l’icône"),
        ("Buscar imagen", "Browse for image", "Choisir une image"),
        ("Volumen", "Volume", "Volume"),
        ("Guardar", "Save", "Enregistrer"),
        ("Editar sonido", "Edit sound", "Modifier le son"),
        ("Audio", "Audio", "Audio"),
        ("Imágenes", "Images", "Images"),
        ("Todos", "All files", "Tous les fichiers"),
        ("Elige un archivo de audio.", "Choose an audio file.", "Choisissez un fichier audio."),
        ("No se encuentra el archivo de audio:\n{0}", "Audio file not found:\n{0}", "Fichier audio introuvable\u00A0:\n{0}"),
    };

    static readonly (string Es, string En, string Fr)[] SoundsSettings =
    {
        ("Ajustes del Soundboard", "Soundboard settings", "Paramètres du Soundboard"),
        ("Filas", "Rows", "Lignes"),
        ("Columnas", "Columns", "Colonnes"),
        ("Importar de nuevo desde Amplitude Soundboard", "Import again from Amplitude Soundboard", "Réimporter depuis Amplitude Soundboard"),
        ("Esto reemplaza TODAS las carpetas y sonidos actuales por los de Amplitude Soundboard.\n¿Continuar?",
         "This replaces ALL current folders and sounds with those from Amplitude Soundboard.\nContinue?",
         "Cela remplace TOUS les dossiers et sons actuels par ceux d’Amplitude Soundboard.\nContinuer\u00A0?"),
        ("Importar", "Import", "Importer"),
        ("Reemplazar", "Replace", "Remplacer"),
        ("Importar de nuevo desde Soundboard", "Import again from Soundboard", "Réimporter depuis Soundboard"),
        ("Esto reemplaza TODAS las carpetas y sonidos actuales por los del Soundboard independiente.\n¿Continuar?",
         "This replaces ALL current folders and sounds with those from the standalone Soundboard.\nContinue?",
         "Cela remplace TOUS les dossiers et sons actuels par ceux du Soundboard autonome.\nContinuer\u00A0?"),
        ("Abrir carpeta de datos", "Open data folder", "Ouvrir le dossier des données"),
        ("Tamaño de la cuadrícula", "Grid size", "Taille de la grille"),
        ("Datos", "Data", "Données"),
        ("Filas y columnas deben ser números entre 1 y 20.", "Rows and columns must be numbers from 1 to 20.", "Les lignes et colonnes doivent être des nombres de 1 à 20."),
        ("Hay sonidos colocados hasta la fila {0} y columna {1}.\nMuévelos antes de reducir la cuadrícula.",
         "There are sounds placed up to row {0} and column {1}.\nMove them before shrinking the grid.",
         "Des sons occupent jusqu’à la ligne {0} et la colonne {1}.\nDéplacez-les avant de réduire la grille."),
        ("No se pudo leer la configuración:\n{0}", "Couldn’t read the settings:\n{0}", "Impossible de lire la configuration\u00A0:\n{0}"),
        ("No se pudieron importar los datos del Soundboard:\n{0}", "Couldn’t import the Soundboard data:\n{0}", "Impossible d’importer les données du Soundboard\u00A0:\n{0}"),
        ("No se pudo importar desde Amplitude:\n{0}", "Couldn’t import from Amplitude:\n{0}", "Impossible d’importer depuis Amplitude\u00A0:\n{0}"),
    };

    static readonly (string Es, string En, string Fr)[] SoundsWidget =
    {
        ("Tus sonidos favoritos (o una carpeta) a un clic, sin abrir la ventana.", "Your favourite sounds (or a folder) one click away, without opening the window.", "Vos sons favoris (ou un dossier) en un clic, sans ouvrir la fenêtre."),
        ("FAVORITOS", "FAVOURITES", "FAVORIS"),
        ("Abrir Soundboard", "Open Soundboard", "Ouvrir le Soundboard"),
        ("Esta carpeta está vacía.", "This folder is empty.", "Ce dossier est vide."),
        ("La carpeta «{0}» ya no existe. Elige otra con el clic derecho.", "The folder “{0}” no longer exists. Right-click to choose another.", "Le dossier «\u00A0{0}\u00A0» n’existe plus. Choisissez-en un autre avec le clic droit."),
        ("Abre el Soundboard y marca sonidos con «Añadir a favoritos» (clic derecho) para tenerlos aquí.", "Open the Soundboard and mark sounds with “Add to favourites” (right-click) to have them here.", "Ouvrez le Soundboard et marquez des sons avec «\u00A0Ajouter aux favoris\u00A0» (clic droit) pour les avoir ici."),
        ("Mostrar favoritos", "Show favourites", "Afficher les favoris"),
        ("Carpeta: {0}", "Folder: {0}", "Dossier\u00A0: {0}"),
        ("{0} columnas", "{0} columns", "{0} colonnes"),
    };
}
