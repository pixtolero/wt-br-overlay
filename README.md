# wt-br-overlay

Overlay Windows pour **War Thunder** qui affiche en temps réel le **battle rating (BR) le plus haut et le plus bas** de la bataille en cours, en s'appuyant sur l'API locale du jeu (`http://localhost:8111`).

> ⚠️ En cours de développement — voir la branche de travail pour le code.

## Principe

Pendant une bataille, War Thunder expose une API HTTP locale sur le port 8111. L'overlay :

1. interroge `/map_obj.json` chaque seconde pour récupérer les véhicules des joueurs (pseudo, camp, classe d'unité) ;
2. résout le BR de chaque unité via une base de données locale (`brdb.json`) ;
3. affiche dans un overlay toujours-au-dessus (click-through) le min/max BR global, puis par équipe (ennemis / alliés).

## Statut

Voir la pull request en cours pour l'implémentation complète (C# WPF, .NET 8).
