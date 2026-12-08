# TP 3 : Prise en main de Rig VR avec OpenXR

**Étudiant :** Yehia – 4ᵉ année ROC, ENIAD Berkane  
**Avertissement :** le projet a été généré sans accès à l'éditeur Unity. Il n'a **pas été compilé ni exécuté** ; aucun résultat expérimental n'est présenté. Les sections « Tests » et « Résultats » sont à compléter après exécution (captures d'écran à ajouter par vos soins).

## 1. Introduction
Ce TP consiste à concevoir un environnement de simulation VR (atelier virtuel et bras robotisé simple) permettant à un opérateur d'interagir avec une cellule robotisée sans matériel physique dédié, grâce à l'architecture XR Interaction Toolkit (XRI).

## 2. Objectifs
1. Créer un projet 3D URP, installer XRI, activer OpenXR, importer Starter Assets et le simulateur.
2. Mettre en place la scène et le XR Origin avec deux contrôleurs, interacteurs direct et par rayon.
3. Intégrer le simulateur clavier/souris.
4. Rendre la cellule interactive : Rigidbody, Collider, XR Grab Interactable, sélection par rayon, TCP.

## 3. Environnement technique
Unity 6.3 LTS (Ubuntu), URP, XR Interaction Toolkit 3.x, XR Plugin Management, OpenXR Plugin, Input System. Pas de casque physique. Versions des paquets (manifest.json) choisies sans vérification : à ajuster dans le Package Manager si nécessaire.

## 4. Configuration OpenXR
Le projet est créé depuis le modèle *Universal 3D*. Les échantillons *Starter Assets* et *XR Interaction Simulator* sont importés par le menu `Tools > TP3 VR > 1`. L'activation du chargeur OpenXR (Project Settings > XR Plug-in Management > Standalone) est **manuelle** (menu `2` ouvre la page). Le simulateur fonctionne sans runtime OpenXR ni casque ; sous Linux, la prise en charge d'OpenXR par l'éditeur est limitée et n'a pas été testée.

## 5. XR Origin
Le script `Tp3RigBuilder` instancie le préfabriqué *XR Origin (XR Rig)* des Starter Assets (repli : menu XRI `GameObject > XR`). Le mode de suivi est réglé sur *Floor*. Le XR Origin contient Camera Offset, la caméra (tête) et deux contrôleurs (mains). Un *XR Interaction Manager* et un *Input Action Manager* (actions « XRI Default Input Actions ») sont ajoutés s'ils sont absents.

## 6. XR Interaction Simulator
Le préfabriqué du simulateur (échantillon XRI) est instancié dans la scène. Il simule le casque et les deux contrôleurs au clavier/souris ; ses touches sont affichées par son propre panneau (non vérifiées ici). Le HUD du projet indique le nombre de périphériques XR simulés détectés par l'Input System.

## 7. Contrôleurs virtuels
Chaque main reçoit : un **XR Direct Interactor** (collider sphérique trigger + Rigidbody cinématique, saisie par *grip*) et un **XR Ray Interactor** (avec ligne visuelle, sélection par *gâchette*). Les actions d'entrée sont copiées depuis l'interacteur existant du rig, lequel est désactivé pour éviter une double saisie. Une sphère colorée matérialise chaque main.

## 8. Cellule robotisée
Atelier : sol, murs, éclairage directionnel, table, poteaux et lisses de sécurité, marquage au sol. Bras simplifié à 4 articulations, hiérarchie : Base → J1 (axe Y) → J2 épaule → UpperArm → J3 coude → Forearm → J4 poignet → EndEffector (bride + doigts) → TCP. Chaque pivot est un GameObject vide ; les limites angulaires sont définies dans `RobotJoint`. **Aucune cinématique inverse** : les articulations sont pilotées directement ; ce n'est pas un robot industriel réel.

## 9. Physique
Objets saisissables (3 cubes, 2 cylindres, 1 balle rebondissante avec `PhysicsMaterial`) : Rigidbody en détection continue + interpolation. Le bras est porté par un Rigidbody cinématique (collider composé). Une zone cible (trigger) s'allume lorsqu'un objet y entre.

## 10. XR Grab Interactable
Chaque objet porte un `XRGrabInteractable` (mode *VelocityTracking*, lancer à la relâche) et un `ResettableObject`. Le « ToolGizmo_Target » (bloc avec axes RGB) joue le rôle de repère de contrôle saisissable.

## 11. Interaction par rayon
Les maillons du robot portent un `XRSimpleInteractable` + `RobotJointSelectable` : survol = surbrillance cyan, sélection = surbrillance jaune et articulation active pour le clavier.

## 12. TCP / Gizmo
Le TCP est un GameObject au bout de l'effecteur avec axes X (rouge), Y (vert), Z (bleu), une sphère et `TcpMarker` (Gizmos dans la Scene view). Le HUD affiche sa position monde et sa distance au ToolGizmo_Target.

## 13. Tests
Voir `Docs/Tests.md` : seule la vérification statique de l'équilibre des accolades a été réalisée ; tous les tests dans Unity restent **à exécuter**.

## 14. Résultats
Aucun résultat expérimental n'est rapporté. À compléter après exécution (captures : hiérarchie, vue Play, saisie, sélection par rayon).

## 15. Limites
- Non compilé / non testé ; versions de paquets et noms de champs XRI supposés (XRI 3.x).
- Pas de cinématique inverse ; le TCP ne suit pas la cible.
- OpenXR avec casque réel non testé ; HUD en superposition d'écran (non visible dans un casque).
- Touches du simulateur dépendantes de la version.

## 16. Conclusion
Le projet fournit une génération reproductible de la scène VR et de la cellule robotisée interactive. La validation dans Unity 6.3 reste à faire par l'étudiant ; les messages `[TP3]` de la console et le menu *Validate Scene* aident à localiser d'éventuels écarts d'API.
