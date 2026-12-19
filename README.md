# wt-br-overlay

Overlay Windows pour **War Thunder** qui affiche en temps réel le **battle rating (BR) le plus haut et le plus bas** de la bataille en cours, en s'appuyant sur l'API locale du jeu (`http://127.0.0.1:8111`).

![statut](https://img.shields.io/badge/plateforme-Windows%2010%2F11-blue) ![dotnet](https://img.shields.io/badge/.NET-8.0-purple)

## Fonctionnement

Pendant une bataille, War Thunder expose une API HTTP locale sur le port 8111. L'overlay :

1. interroge `/map_obj.json` chaque seconde pour récupérer les véhicules des joueurs (pseudo, camp allié/ennemi, classe d'unité, icône) ;
2. surveille en option le `game.log` du jeu pour identifier le véhicule exact de chaque joueur ;
3. résout le BR de chaque unité via une base de données locale (`brdb.json`) ;
4. affiche dans un overlay toujours-au-dessus et click-through le BR min/max global, puis par équipe.

## Limitation connue (importante)

L'API locale de War Thunder **n'expose pas le BR des autres joueurs** : elle donne leur classe d'unité (char lourd, chasseur, destroyer…), pas le véhicule précis. Le BR affiché est donc **une estimation** :

- **Sans `game.log`** : BR estimé d'après la classe d'unité (`typical` dans `brdb.json`).
- **Avec `game.log`** : quand le véhicule exact d'un joueur est identifié, son BR réel est utilisé (table `vehicles` de `brdb.json`).

La table `vehicles` livrée est un exemple minuscule : utilise le dump de débogage (menu tray) pour récupérer les identifiants réels émis par ton `game.log` et complète `brdb.json` (voir ci-dessous). Les patterns de parsing du `game.log` sont expérimentaux et ajustables dans les réglages.

## Utilisation

- L'overlay apparaît dès qu'une bataille est active.
- **Affichage plein écran** : un overlay externe ne peut pas passer au-dessus d'un plein écran *exclusif* (réservé au jeu). Dans les options graphiques de War Thunder, choisir **« Fenêtré sans bordure »** — visuellement identique — pour que l'overlay s'affiche par-dessus. L'app ré-asserte son statut topmost toutes les 2 secondes pour rester au-dessus du jeu.
- `Ctrl+Alt+B` : afficher / masquer l'overlay.
- `Ctrl+Alt+E` : mode déplacement (l'overlay devient cliquable et déplaçable, bordure orange).
- Icône tray : moniteur, dump de débogage, quitter.

### Moniteur sur second écran

Si tu as un second écran, tu peux garder War Thunder en **plein écran** sur le premier et afficher l'app en fenêtre normale sur le second :

- menu tray → **« Moniteur 2e écran (BR en direct) »** : fenêtre avec BR min/max en grand et la liste live des joueurs (BR, camp, pseudo, classe) ;
- par défaut elle se place automatiquement sur le premier écran non principal ; « Ouvrir le moniteur au démarrage (si 2e écran) » l'ouvre automatiquement au lancement ;
- sa position est mémorisée (`MonitorLeft`/`MonitorTop` dans les réglages, ou `MonitorAutoPlace: false` pour la placer toi-même).

## Réglages

`%APPDATA%\WTBrOverlay\settings.json` (créé au premier lancement) :

```json
{
  "Left": 60,
  "Top": 60,
  "Opacity": 1.0,
  "ShowWhenWaiting": true,
  "PollIntervalMs": 1000,
  "ApiBaseUrl": "http://127.0.0.1:8111",
  "EnableGameLog": true,
  "GameLogPath": null,
  "GameLogPatterns": null,
  "MonitorLeft": -1,
  "MonitorTop": -1,
  "MonitorAutoPlace": true,
  "MonitorOnStartup": false
}
```

`GameLogPath` : chemin vers `game.log` si la détection automatique échoue (Steam : `...\Steam\steamapps\common\War Thunder\game.log`).
`GameLogPatterns` : liste de regex avec groupes nommés `actor` et `vehicle`.

## Base de données BR

Deux fichiers possibles (le premier trouvé gagne) :

1. `%APPDATA%\WTBrOverlay\brdb.json` (ta personnalisation) ;
2. `brdb.json` à côté de l'exécutable (celui du dépôt).

Format :

```json
{
  "classes": { "heavy tank": { "min": 1.0, "max": 10.7, "typical": 6.7 } },
  "vehicles": { "ussr_t_34_85": { "br": 5.7, "name": "T-34-85" } }
}
```

### Générer `brdb.json` depuis WarThunder-Vehicles-API

Le script `tools/generate_brdb.py` remplit la table `vehicles` (BR exact par identifiant) à partir de [WarThunder-Vehicles-API](https://github.com/Sgambe33/WarThunder-Vehicles-API) (données issues de datamines, licence GPL-3.0, quota de 10 000 requêtes / 72 h : télécharge une seule fois) :

```bash
python tools/generate_brdb.py --input vehicles.json            # export déjà téléchargé
python tools/generate_brdb.py --url https://wtvehiclesapi.duckdns.org/<endpoint-liste>
python tools/generate_brdb.py --input vehicles.json --mode arcade   # realistic (défaut) | arcade | simulator
```

Les `classes` existantes sont conservées (min/max recalculés, `typical` gardé) ; les `vehicle_type` sans classe correspondante sont listés pour que tu les ajoutes. Les identifiants de l'API doivent correspondre à ceux émis par `game.log` : vérifie-le avec le dump de débogage.

## Dump de débogage

Menu tray → *Dump débogage* : écrit sur le bureau le dernier JSON brut de `/map_obj.json` (`wtbr-dump-map_obj.json`) et un échantillon des dernières lignes lues du `game.log` (`wtbr-dump-gamelog.txt`) — utile pour compléter `brdb.json` et ajuster les patterns.

Diagnostic en continu : `%APPDATA%\WTBrOverlay\log.txt` (limité à ~1 Mo, l'ancien contenu passe dans `log.old.txt`) (démarrage, états de l'API, exceptions) et `%APPDATA%\WTBrOverlay\last-map_obj.json` (dernière réponse brute de l'API, écrasé à chaque requête réussie).

## Build

Sous Windows, avec le SDK .NET 8 :

```bash
dotnet build WTBrOverlay.sln
dotnet test tests/WTBrOverlay.Core.Tests
```

Exécutable autonome (un seul .exe) :

```bash
dotnet publish src/WTBrOverlay.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

## Structure

- `src/WTBrOverlay.Core` : parsing de l'API, base BR, calcul des résumés, surveillance du `game.log` (testable, sans dépendance WPF).
- `src/WTBrOverlay.App` : overlay WPF (fenêtre click-through, hotkeys globaux, tray), poller, fenêtre des joueurs.
- `tests/WTBrOverlay.Core.Tests` : tests xunit du cœur.

## Avertissement

Outil externe en lecture seule qui n'interagit pas avec le processus du jeu (API HTTP locale officiellement accessible). Utilise-le à tes propres risques et vérifie qu'il reste conforme aux règles de Gaijin au moment où tu l'utilises.
