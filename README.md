# SubwayRunner · Projet 5

**ENSAM Casablanca · Département Génie Électrique · Master, formation initiale**  
Encadrement par Abdelhakim EL Ghayoubi · Unity 6000.6.10f1 · C# · Windows x86-64

[Rapport PDF](docs/Rapport-SubwayRunner.pdf) | [Soutenance PowerPoint](docs/Soutenance-SubwayRunner.pptx) | [Rapport Word](docs/Rapport-SubwayRunner.docx) | [Oral](docs/Oral-et-questions.docx)

![Parcours sur les trains](docs/parcours.png)

**Version publique du projet valide localement au commit `674d8a9`.** Les tests decrits concernent le projet complet. Cette copie permet la revue du code. Pour jouer, restaurer les ressources sous licence avant le premier import. Les schemas remplacent les captures du jeu dans les documents.

SubwayRunner est un jeu de course infinie en 3D. Le personnage avance automatiquement sur trois voies. Le joueur anticipe les obstacles, choisit un passage au sol ou sur les toits et cherche à battre son record avant que l’inspecteur ne le rattrape.

Le projet étudie trois problèmes de programmation temps réel. Comment rendre une commande réactive sans traverser les obstacles ? Comment renouveler une piste sans créer une infinité de tronçons ? Comment reproduire une course pour la tester malgré la diversité des situations ?

[Installation](#installation) · [Commandes](#commandes) · [Architecture](#architecture) · [Conformité](#conformité) · [Tests](#tests) · [Limites](#limites)

## Installation

### Restaurer les ressources locales

1. Cloner le projet avec `git clone https://github.com/hibaelazzouni2-cpu/SubwayRunner.git`. Fermer Unity avant de copier les fichiers.
2. Consulter la [liste exacte des fichiers exclus](docs/exclusions.txt). Obtenir les fichiers autorises aupres des titulaires des droits ou utiliser ses propres ressources. Les captures sous `docs/images` et `Assets/Screenshots` sont facultatives.
3. Pour les originaux sous licence, copier les fichiers aux chemins indiques, puis extraire [les parametres d'import Unity](docs/importers.zip) a la racine du clone. Ce ZIP contient uniquement les fichiers .meta. Il conserve les GUID references par la scene et les prefabs.
4. Dans `Assets/Characters`, restaurer le coureur, ses animations et sa texture. Dans `Assets/inspector`, restaurer le poursuivant et sa texture. Dans `Assets/Models/SubwayEnvironment`, remettre le decor FBX et ses textures BMP/PNG. Pour des modeles de remplacement, importer avec de nouveaux GUID, configurer les avatars et reaffecter les maillages, materiaux et clips aux prefabs, a la scene et aux controleurs Animator. Verifier les references manquantes dans la Console.
5. Pour le son, placer les pistes et effets autorises dans `Assets/Resources/SubwayAudio` avec les noms du manifeste. La boucle principale utilise `ClassicMainTheme.mp3`. Placer la planche des fresques dans `Assets/Resources/RailwayArt/RailwayMurals.png`. Les droits sur ces fichiers n'ont pas pu etre confirmes.
6. Garder les ressources sous licence dans la copie locale. L'executable Windows et les mesures de validation cites dans le rapport concernent la livraison locale.

### Ouvrir les sources

1. Installer Unity Editor **6000.6.10f1** avec Unity Hub et le support Windows pour reconstruire l’exécutable.
2. Ajouter le dossier contenant `Assets`, `Packages` et `ProjectSettings` à Unity Hub. Attendre la restauration des packages et l’import des assets. Le manifeste référence Unity MCP par Git et nécessite Git et un accès réseau lors d’une première résolution.
3. Ouvrir [SubwayRunner.unity](Assets/Scenes/SubwayRunner.unity), démarrer le Play Mode, donner le focus à la vue Game et sélectionner **PLAY**.
4. Pour reconstruire, ouvrir les profils de build, choisir Windows x86-64 et la scène principale seule. Désactiver Development Build et Script Debugging. Choisir `Builds/Windows/SubwayRunner.exe`.

Le jeu utilise Universal Render Pipeline 17.6.0, Input System 1.20.1, Animator, TextMesh Pro et des composants d’interface Unity. Le serveur MCP sert aux essais dans l’éditeur. Il n’est pas nécessaire au joueur Windows.

## Commandes

| Action | Touche |
|---|---|
| Voie gauche ou droite | ← et → ou emplacements A et D du clavier QWERTY |
| Sauter | Espace |
| Rouler sous un panneau | ↓ ou S |
| Consommer un Hoverboard disponible | H |
| Valider le bouton sélectionné | Entrée |

Sur un clavier AZERTY, préférer les flèches. Le saut et la roulade démarrent au sol. Pendant 0,8 seconde, la capsule passe de 2 à 1,1 m et retrouve sa hauteur lorsqu’il y a assez de place.


## Architecture

| Dossier ou script | Rôle |
|---|---|
| [RunnerInput](Assets/Scripts/Player/RunnerInput.cs) | Convertit les touches en demandes de déplacement et d’action. |
| [RunnerController](Assets/Scripts/Player/RunnerController.cs) | Applique la gravité, la translation et les collisions avec CharacterController. Publie PlayerDied. |
| [TrackGenerator](Assets/Scripts/Track/TrackGenerator.cs) | Calcule la distance et la fenêtre de tronçons requise. |
| [ChunkPool](Assets/Scripts/Track/ChunkPool.cs) | Réaffecte les huit objets en fonction de leur indice. |
| [TrackSectionTemplate](Assets/Scripts/Track/TrackSectionTemplate.cs) et [TrackChunk](Assets/Scripts/Track/TrackChunk.cs) | Sélectionnent les configurations et placent obstacles, décors et objets. |
| [DifficultyCurve](Assets/Scripts/Track/DifficultyCurve.cs) | Évalue les deux courbes et borne la vitesse. |
| [PowerUpManager](Assets/Scripts/Player/PowerUpManager.cs) | Suit les effets actifs et leurs coroutines par type. |
| [RunnerScore](Assets/Scripts/Player/RunnerScore.cs) et [RunnerGameOver](Assets/Scripts/Player/RunnerGameOver.cs) | Gèrent score, record, capture et relance. |
| [RunnerHud](Assets/Scripts/Player/RunnerHud.cs) et [RunnerAudio](Assets/Scripts/Player/RunnerAudio.cs) | Affichent les résultats, pilotent les menus et les volumes. |

### Piste et difficulté

Un indice de tronçon est la partie entière de la distance divisée par 30. Le slot réutilisé est l’indice modulo 8. Au démarrage, six sections sont actives. Les deux suivantes complètent progressivement la fenêtre avec les deux tronçons derrière le joueur. Le nombre d’instances reste égal à huit.

Les [huit modèles](Assets/Resources/TrackSections) partagent les mêmes ressources graphiques. Le générateur combine la graine 2026, l’indice et la densité pour conserver une disposition reproductible.

- [Chunk01_ClearTrack](Assets/Resources/TrackSections/Chunk01_ClearTrack.asset)
- [Chunk02_Trains](Assets/Resources/TrackSections/Chunk02_Trains.asset)
- [Chunk03_JumpBarriers](Assets/Resources/TrackSections/Chunk03_JumpBarriers.asset)
- [Chunk04_RollPanels](Assets/Resources/TrackSections/Chunk04_RollPanels.asset)
- [Chunk05_Ramps](Assets/Resources/TrackSections/Chunk05_Ramps.asset)
- [Chunk06_TrainRoofs](Assets/Resources/TrackSections/Chunk06_TrainRoofs.asset)
- [Chunk07_Tunnels](Assets/Resources/TrackSections/Chunk07_Tunnels.asset)
- [Chunk08_MixedObstaclesAndPowerUps](Assets/Resources/TrackSections/Chunk08_MixedObstaclesAndPowerUps.asset)

Les points de contrôle des deux courbes sont 8 m/s et 45 % au départ, 12 m/s et 65 % à 180 m, puis 20 m/s et 90 % à 480 m. La densité règle les tirages d’obstacles. Elle ne prédit pas un pourcentage exact d’occupation de toutes les voies.

### Animation, bonus et sauvegarde

La vitesse alimente **Speed**. **Jump** et **Roll** déclenchent le saut et la roulade. **Grounded**, **Rolling** et **Death** complètent les transitions. Le personnage chute lors d’une collision fatale et l’inspecteur le capture.

Les trois effets obligatoires implémentent `IPowerUp`. Le Magnet attire les pièces à 5 m, les JumpBoots doublent la hauteur du saut et le ScoreMultiplier double les points. Une nouvelle collecte réinitialise la coroutine du même type. Chaque autre effet conserve son propre délai de dix secondes.

Chaque mètre supplémentaire et chaque pièce rapportent un point avant multiplicateur. Word Hunt ajoute 1 000 points pour les 22 lettres de « TECHNOLOGIES IMMERSIVES ». La Mystery Box s’ouvre après la course et accorde un Hoverboard qui absorbe une collision. Le Jetpack ouvre une trajectoire de pièces sur trois voies. Les tunnels, fresques et affiches ponctuent la course.


Le record est conservé dans `SubwayRunner.BestScore` et les planches dans `SubwayRunner.Hoverboards`. Les préférences audio utilisent `SubwayRunner.MusicVolume` et `SubwayRunner.EffectsVolume`. Unity sépare les emplacements de l’éditeur et du lecteur Windows. Le nom de produit livré est SubwayRunner. Les anciennes données du produit « Subway Runner » restent dans leur espace d’origine.

## Conformité

| Vérification | Mesure ou constat | Statut |
|---|---|:---:|
| 1. Déplacement automatique | CharacterController actif, départ à 8 m/s. | PASS |
| 2. Trois voies et transition fluide | X = −2, 0 et 2 m, avec 38 positions intermédiaires échantillonnées. | PASS |
| 3. Saut gravitationnel | Gravité de −9,81 m/s², élévation mesurée de 0,9197 m. | PASS |
| 4. Roulade | Cible 0,8 s, mesure 0,8056 s. Capsule de 2 à 1,1 m puis retour à 2 m. | PASS |
| 5. Tronçons | Huit ScriptableObjects distincts de 30 m chargés dans le pool. | PASS |
| 6. Obstacles et pièces | Barrières, panneaux, trains fixes, rampes et lignes de pièces sur les toits. | PASS |
| 7. Génération | Cinq sections en avance à chaque changement de section. | PASS |
| 8. Recyclage | Huit instances, 188 réaffectations en cinq minutes. | PASS |
| 9. Difficulté | Deux AnimationCurve pour la vitesse et la densité. | PASS |
| 10. Paramètres Animator | Speed de type Float, Jump et Roll de type Trigger. | PASS |
| 11. Mouvements animés | Course, saut, roulade et chute confirmés par les clips actifs. | PASS |
| 12. Magnet | Attraction à 5,00 m, aucune à 5,01 m. | PASS |
| 13. JumpBoots | Élévation de 1,8400 m contre 0,9197 m sans bonus. | PASS |
| 14. ScoreMultiplier | Dix pièces donnent 20 points au lieu de 10. | PASS |
| 15. Bonus temporisés | IPowerUp et coroutines, coexistence et remise à 10 s. | PASS |
| 16. Fin de course | PlayerDied unique, résultats, distance, pièces et record persistant. | PASS |

## Tests

Mesures de la livraison sous Unity MCP en Play Mode. Les commandes et plusieurs ramassages ont été injectés dans les composants. Les obstacles mortels ont été isolés pour la mesure continue. La collision fatale, la rampe et le lecteur Windows ont fait l’objet de contrôles distincts.

| Vérification | Mesure ou constat | Statut |
|---|---|:---:|
| 1. Bornes des voies | 62 commandes. Indice minimal 0 et maximal 2. | PASS |
| 2. Actions en vol | 37 paires de demandes en saut normal et 49 avec bottes. Aucune acceptée. | PASS |
| 3. Endurance | 300,008 s de jeu, 5 726,48 m, 13 273 images et huit objets distincts. | PASS |
| 4. Graine 2026 | Dix empreintes de gameplay sur dix identiques entre deux lancements. | PASS |
| 5. Vitesse | À 300,42 m, 14,8321 m/s pour 14,8322 attendus. Consigne plafonnée à 20 m/s. | PASS |
| 6. Collision mortelle | Un événement, une présentation des résultats et un affichage du Game Over. | PASS |
| 7. Animations | Jake@Running, Jake_Jump, Jake_Roll et Jake_Fall observés aux actions correspondantes. | PASS |
| 8. Bonus | Trois effets simultanés, renouvelés de 6,997 à 10 s et expirés à 10,0082 s. | PASS |

Le record temporaire de 6 797 a été relu après PLAY AGAIN. L’ancien profil conserve ses 10 433 points et ses deux Hoverboards. La rampe a donné 40 mesures de contact sur 40. Le lecteur Windows a confirmé les commandes, la collecte, les bonus, la collision frontale avec un train, le Game Over, la reprise et la sortie avec le code 0.

## Clés et navigation


[KeyPickup](Assets/Scripts/Track/KeyPickup.cs) apparaît sur la voie dégagée des tronçons d’indice divisible par cinq, dès le tronçon 0. La clé disparaît au contact, le compteur bleu passe de 0 à 1 et `SubwayRunner.Keys` conserve le total après le retour au menu. Les boutons sont gérés par [RunnerHud.Menu](Assets/Scripts/Player/RunnerHud.Menu.cs).

## Limites

- Le retour à l’accueil est disponible depuis les résultats. Le bouton QUIT est disponible à l’accueil.
- Le tronçon sans obstacle est rare avec la graine 2026. Il a été validé séparément à l’indice 3454. Les tests de répétabilité concernent le gameplay et non chaque détail décoratif.
- Unity a produit 508 avertissements et aucune erreur pour le build. 506 concernent Unity AI Inference 2.6.1, dont 460 pour ConvGeneric. Les deux autres portent sur le précalcul d’une collision et la liaison aux services Unity.
- Une suite de tests permanente, une vérification sur plusieurs configurations matérielles et une analyse des shaders inutilisés faciliteraient les livraisons suivantes.
