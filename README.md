# Tactical Color

Application Windows 10/11 (WPF, .NET 10) qui modifie réellement le rendu des couleurs de l'écran, écran par écran.

## État réel du projet (à lire)

Ce code source a été écrit sans accès à Windows ni à un SDK .NET. **Il n'a jamais été compilé ni exécuté.**
Seuls les éléments suivants ont été vérifiés : validité XML de tous les fichiers XAML/csproj, et la logique des courbes (portage Python des mêmes formules). Attendez-vous à corriger quelques erreurs de compilation ou de mise en page au premier build, puis testez chaque fonction sur votre machine. L'installateur n'a pas été généré : seul son script est fourni.

## Compiler

Prérequis : Windows 10/11 x64, SDK .NET 10, Inno Setup 6 (optionnel, pour l'installateur).

    dotnet run --project tests/CoreSelfTest      # auto-test du noyau couleur (formules, .cube, export)
    dotnet run --project src/TacticalColor       # lancer l'application
    powershell -ExecutionPolicy Bypass -File build.ps1   # test + exe autonome (publish\) + installateur (dist\)

## Comment les filtres sont appliqués

| Élément | API Windows | Portée |
|---|---|---|
| Brightness, Contrast, Gamma, Exposure, Shadows, Midtones, Highlights, Temperature, Tint, RGB, Lift/Gamma/Gain, LUT | Rampe gamma GDI `SetDeviceGammaRamp` (256 entrées x3, 16 bits) | Par écran |
| Saturation | `MagSetFullscreenColorEffect` (matrice 5x5) | Tout le bureau (écran principal comme référence) |

Aucune capture vidéo, aucune injection, aucun pilote, aucun fichier de jeu touché.

## Limites assumées

- Clarity et Dehaze : approximations tonales (courbe en S, point noir). Pas de traitement spatial.
- LUT 3D : appliquée par projection sur l'axe gris. Les LUT 1D sont fidèles. L'export "avec mes réglages" cuit la LUT complète (33³) et conserve tout.
- Plein écran exclusif : la saturation (Magnification) ne s'applique pas ; la rampe gamma peut être conservée ou ignorée selon jeu et pilote. HDR : rampe possiblement ignorée.
- Windows peut refuser une rampe extrême : atténuation automatique, signalée dans l'écran concerné.
- Conflits possibles avec Night Light, vibrance NVIDIA/AMD, outils de calibrage.
- Politique anti-triche non garantie : vérifiez auprès des éditeurs.

## Restauration

Bouton "Restaurer Windows" (menu latéral), page Réglages, ou simplement quitter l'application (menu de la zone de notification). Un indicateur d'arrêt non propre évite de prendre une rampe modifiée pour la rampe d'origine.

## Données locales

`%APPDATA%\TacticalColor` : `state.json`, `profiles.json`, `luts\*.cube`, `crash.log`.

## Structure

    src/TacticalColor/Core       ColorSettings, ColorPipeline (maths), CubeLut (.cube)
    src/TacticalColor/Native     P/Invoke documentés (GDI, User32, Magnification)
    src/TacticalColor/Services   écrans/EDID, moteur, profils, LUT, raccourcis, aperçu
    src/TacticalColor/ViewModels MainViewModel, commandes
    src/TacticalColor/Views      fenêtre, 5 pages, curseur précis, aperçu
    tests/CoreSelfTest           auto-test console du noyau (sans WPF)
    installer/TacticalColor.iss  script Inno Setup
