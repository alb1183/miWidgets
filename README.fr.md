<div align="center">

[English](README.md) · [Español](README.es.md) · **Français**

<img src="docs/img/icono.png" width="88" alt="">

# MiWidgets

**Widgets de bureau et outils pour Windows, dans une seule application légère.**
Horloge, météo, calendrier Outlook, tâches, calculatrice, lecture en cours, capteurs du PC, réseau et une table de sons,
avec 30 thèmes qui changent instantanément. En français, anglais et espagnol.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows11&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/WPF-C%23-7C6CF2)
![Thèmes](https://img.shields.io/badge/th%C3%A8mes-30-CDA869)
![Langues](https://img.shields.io/badge/langues-FR%20%7C%20EN%20%7C%20ES-7C6CF2)
![Sans administrateur](https://img.shields.io/badge/sans-administrateur-E8806F)

<br>

<img src="docs/img/fr/hero.png" alt="Bureau avec les widgets de MiWidgets : horloge, météo, multimédia, agenda, réseau, mois, graphique des capteurs, capteurs et calculatrice" width="100%">

</div>

---

## ✨ Ce qu’il y a dedans

<table>
<tr>
<td width="50%" valign="top">

### 🗓️ Votre journée
- **Agenda** et **Mois** : votre calendrier Outlook / Microsoft 365, avec la réunion en cours et son lien Teams.
- **Tâches** : à faire avec groupes (`#client`), couleurs, échéances, notes et glisser pour réordonner.
- **Horloge** et **Note** adhésive (vous pouvez en avoir plusieurs).

</td>
<td width="50%" valign="top">

### 🖥️ Votre PC
- **Capteurs** : températures, charges et ventilateurs (CPU, GPU, RAM, disques).
- **Graphique des capteurs** : la dernière heure, jusqu’à 4 capteurs.
- **Réseau** : ping, gigue, pertes et trafic en direct.
- Un **moniteur matériel** complet dans sa propre fenêtre.

</td>
</tr>
<tr>
<td valign="top">

### 🎵 Musique et sons
- **Multimédia** : ce qui joue dans Spotify, le navigateur ou n’importe quelle appli, avec pochette et commandes.
- **Soundboard** : boutons de sons avec dossiers, favoris dans un widget et *Tout arrêter*.

</td>
<td valign="top">

### 🧮 Utilitaires
- **Calculatrice** sur une ligne : `1 250,5 * 21%`, `5 Go en Mo`, `100 USD en EUR`, `jours jusqu'au 15/03`…
- **Météo** : maintenant et heure par heure, pour n’importe quelle ville (Open-Meteo, sans compte).
- **30 thèmes** : sombres, néon et clairs.

</td>
</tr>
</table>

## 🎨 30 thèmes, instantanément

Des sombres tranquilles, des néons lumineux et des clairs. Ils se choisissent dans l’onglet *Thèmes* et tout
(fenêtres et widgets) se redessine sans redémarrer.

<p align="center"><img src="docs/img/fr/themes.png" alt="Douze des trente thèmes : Nuit, Minuit, Espresso, Forêt, Néon violet, Synthwave, Cyberpunk, Terminal, Aurore, Clair, Sable et Lavande" width="100%"></p>

<details>
<summary><b>Voir l’onglet Thèmes en mouvement</b></summary>
<br>
<p align="center"><img src="docs/img/fr/themes.gif" alt="L’onglet Thèmes passant par plusieurs thèmes" width="80%"></p>

| Groupe | Thèmes |
|---|---|
| **Sombres** | Nuit, Minuit, Obsidienne, Espresso, Ambre, Bordeaux, Prune, Indigo, Ardoise, Abysse, Sauge, Nordique, Forêt, Graphite |
| **Néon et couleur** | Néon violet, Néon rose, Cyberpunk, Synthwave, Terminal, Néon bleu, Acide, Laser, Aurore, Arcade |
| **Clairs** | Clair, Neige, Sable, Menthe, Lavande, Pétale |

</details>

## 🧩 Plus de widgets

<p align="center">
<img src="docs/img/fr/w-sensors.png" alt="Widget Capteurs" height="300">
<img src="docs/img/fr/w-calculator.png" alt="Widget Calculatrice avec historique et pavé" height="300">
</p>
<p align="center">
<img src="docs/img/fr/w-soundboard.png" alt="Widget Soundboard avec favoris" height="170">
<img src="docs/img/fr/w-note.png" alt="Widget Note" height="170">
</p>

## 🪟 Les fenêtres

<table>
<tr>
<td width="50%"><img src="docs/img/fr/window-widgets.png" alt="Fenêtre principale : galerie de widgets"><p align="center"><sub><b>Galerie</b> : ajoutez des widgets en un clic</sub></p></td>
<td width="50%"><img src="docs/img/fr/window-themes.png" alt="Fenêtre principale : onglet Thèmes"><p align="center"><sub><b>Thèmes</b> : aperçu en direct avant de l’appliquer</sub></p></td>
</tr>
<tr>
<td><img src="docs/img/fr/monitor.png" alt="Moniteur matériel"><p align="center"><sub><b>Moniteur matériel</b> : tous les capteurs, avec minimum et maximum</sub></p></td>
<td><img src="docs/img/fr/soundboard.png" alt="Soundboard"><p align="center"><sub><b>Soundboard</b> : glissez vos fichiers audio et choisissez la sortie</sub></p></td>
</tr>
</table>

## 🚀 Démarrer

1. Installez le **[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)** (x64).
2. Téléchargez `MiWidgets.exe` et `MiWidgets.Sensors.exe` depuis [**Releases**](../../releases) et gardez-les **dans le même dossier**.
3. Ouvrez `MiWidgets.exe`. Pas besoin d’administrateur.
4. Dans *Widgets* → **Ajouter**, puis faites-les glisser où vous voulez.

L’application suit la langue de Windows (français, anglais ou espagnol ; pour toute autre langue, l’anglais).
Vous pouvez la changer dans *Paramètres* → *Langue*.

> [!TIP]
> Pour lire **tous** les capteurs (CPU, carte mère, ventilateurs), cliquez sur l’avis « Sans administrateur… » du moniteur :
> Windows demande l’autorisation **une seule fois** et une tâche planifiée lance ensuite le lecteur de capteurs sans autre avertissement.
> L’application principale reste sans élévation.

## 🖱️ Prise en main

| Je veux… | Comment |
|---|---|
| Déplacer un widget | Le faire glisser (sauf si *Verrouiller la position* est activé) |
| Voir ses options | **Clic droit** sur le widget |
| Changer de thème | Onglet *Thèmes*, ou clic droit sur un widget → *Changer de thème…* |
| Retrouver un widget perdu | *Sur le bureau* → bouton en forme d’œil (il clignote) |
| Les masquer tous | Bouton *Masquer les widgets* ou menu de la zone de notification |
| Lancer avec Windows, opacité, langue | *Paramètres* (la langue suit Windows sauf si vous en choisissez une autre) |
| Voir mon calendrier | Widget Agenda ou Mois → *Se connecter* (comptes Windows) |
| Ajouter une tâche | Écrire et **Entrée** ; `#travail relire le rapport` la met dans le groupe « travail » |
| Calculer | Écrire l’opération ; **Entrée** l’enregistre dans l’historique. Clic droit → *Exemples…* |
| Arrêter tous les sons | **Échap** dans le Soundboard, *Tout arrêter* ou la zone de notification |

<details>
<summary><b>Tous les détails, widget par widget</b></summary>

| Widget | Détails |
|---|---|
| **Agenda / Mois** | Clic sur un événement : l’ouvre dans Outlook. Clic droit : ouvrir dans le navigateur, calendriers visibles, changer de compte, se déconnecter. Rechargement toutes les 10 min. Ne demande que l’accès en **lecture** au calendrier (`Calendars.Read`). |
| **Tâches** | Cercle : terminée. Clic : voir la note ; double-clic : modifier (texte, groupe, échéance, couleur, note). Glisser : réordonner ou changer de groupe. Clic sur un groupe pour le replier. L’ancienneté passe en corail après un mois. Clic droit → *Afficher un seul groupe…*, *Afficher les terminées*, *Supprimer les terminées*. Tous les widgets Tâches partagent la liste. Redimensionnable. |
| **Calculatrice** | Virgule décimale et espace pour les milliers (`1 250,5`) ; `350 - 15%` ; `^`, `mod`, `racine()`, `arrondi()`… Conversions avec `en` : `5 Go en Mo`, `72 F en C`, `1 h 30 min en min`, `100 USD en EUR` (taux de la BCE). Dates : `aujourd'hui + 45 jours`, `jours jusqu'au 15/03`, `24/12/2026 - aujourd'hui`. ↑/↓ parcourent l’historique ; clic sur un résultat pour le copier. Pavé numérique en option. |
| **Multimédia** | Suit ce que Windows considère en lecture. Clic sur la barre pour avancer. Clic droit → *Suivre ce qui joue* / *Seulement &lt;appli&gt;* et *Afficher l’album*. |
| **Météo** | *Choisir la ville* (recherche Open-Meteo, sans compte ni clé). Mise à jour toutes les 15 min. |
| **Réseau** | Serveur de ping configurable (par défaut `1.1.1.1`), toutes les 2 s ; trafic en octets ou en bits. |
| **Capteurs** | Choisissez les capteurs avec l’étoile du moniteur ; le premier s’affiche en grand. |
| **Graphique des capteurs** | Jusqu’à 4 capteurs, les 5/15/30/60 dernières minutes. Redimensionnable. |
| **Soundboard** | Favoris (étoile dorée dans la fenêtre) ou un dossier. Le bouton ↗ ouvre la fenêtre. |
| **Note** | S’enregistre toute seule. Redimensionnable depuis le coin. |

- Fermer la fenêtre laisse l’application dans la **zone de notification** ; *Quitter* depuis celle-ci.
- Les widgets restent visibles après **Win+D** et n’apparaissent ni dans Alt+Tab ni dans la barre des tâches.
- Une seule copie à la fois : rouvrir le .exe affiche la fenêtre de celle déjà ouverte.

</details>

## 🔒 Confidentialité

- Tout est stocké **sur votre PC**, dans `%LOCALAPPDATA%\MiWidgets`. Pas de télémétrie ni de compte propre.
- Le calendrier utilise la connexion de Windows (WAM) : c’est Windows qui garde les jetons ; l’application n’enregistre
  ni noms, ni adresses, ni objets.
- Connexions Internet : Microsoft Graph (si vous vous connectez), [Open-Meteo](https://open-meteo.com) (Météo),
  [Frankfurter](https://frankfurter.dev) (devises de la calculatrice) et le ping du widget Réseau.

## 🛠️ Compiler

Il faut le **SDK .NET 10** et [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
cloné **à côté** de ce dépôt (le lecteur de capteurs le référence comme `..\..\LibreHardwareMonitor`).

```powershell
foreach ($p in "MiWidgets", "MiWidgets.Sensors") {
  dotnet publish $p -c Release -p:Platform=x64 -r win-x64 --self-contained false `
      -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o MiWidgets\publish
}
```

Architecture, format des données, comment ajouter un widget ou une traduction, et les vérifications sans fenêtre
(`--preview`, qui génère toutes les captures de ce README avec des données inventées) :
**[docs/DESARROLLO.md](docs/DESARROLLO.md)** (en espagnol).

## 🙏 Merci à

[LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (capteurs) ·
[NAudio](https://github.com/naudio/NAudio) (audio) ·
[MSAL.NET](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet) (connexion) ·
[Open-Meteo](https://open-meteo.com) (météo) ·
[Frankfurter](https://frankfurter.dev) (taux de change de la BCE)
