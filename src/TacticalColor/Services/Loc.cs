using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>
    /// Tous les textes de l'interface, en français et en anglais.
    /// Changer <see cref="Lang"/> rafraîchit toutes les liaisons : l'application
    /// bascule de langue sans redémarrer.
    /// </summary>
    public sealed class Loc : ObservableObject
    {
        public static Loc I { get; } = new Loc();

        string _lang = "fr";

        /// <summary>« fr » ou « en ». Toute autre valeur retombe sur le français.</summary>
        public string Lang
        {
            get => _lang;
            set
            {
                var v = value == "en" ? "en" : "fr";
                if (_lang == v) return;
                _lang = v;
                Raise(string.Empty);   // rafraîchit toutes les liaisons d'un coup
            }
        }

        string S(string fr, string en) => _lang == "en" ? en : fr;

        public string Brand => S("COLOR VISION", "COLOR VISION");
        public string TabHome => S("ACCUEIL", "HOME");
        public string TabLut => S("3D LUT", "3D LUT");
        public string TabProfiles => S("PROFILS", "PRESETS");
        public string TabDisplays => S("ÉCRANS", "DISPLAYS");
        public string TabSettings => S("RÉGLAGES", "SETTINGS");
        public string TipDisplayCount => S("Écrans détectés. L'écran ciblé se choisit sur la page Accueil ou sur la page Écrans.", "Detected displays. The target display is picked on the Home page or the Displays page.");
        public string TipTogglePower => S("Activer ou désactiver les filtres", "Turn the filters on or off");
        public string Profiles => S("PROFILS", "PRESETS");
        public string TipNewProfile => S("Créer un profil à partir des réglages actuels de l'écran ciblé", "Create a preset from the target display's current settings");
        public string FiltersOn => S("Filtres actifs", "Filters on");
        public string SecBasic => S("BASIQUE", "BASIC");
        public string SecColour => S("COULEUR", "COLOUR");
        public string SecTones => S("TONS", "TONES");
        public string TipResetSection => S("Remettre les réglages de cette section à zéro", "Reset this section to zero");
        public string TipFold => S("Replier ou déplier", "Fold or unfold");
        public string Brightness => S("Luminosité", "Brightness");
        public string Contrast => S("Contraste", "Contrast");
        public string Gamma => S("Gamma", "Gamma");
        public string Exposure => S("Exposition", "Exposure");
        public string Saturation => S("Saturation", "Saturation");
        public string Temperature => S("Température", "Temperature");
        public string Tint => S("Teinte", "Tint");
        public string Red => S("Rouge", "Red");
        public string Green => S("Vert", "Green");
        public string Blue => S("Bleu", "Blue");
        public string Shadows => S("Ombres", "Shadows");
        public string Highlights => S("Hautes lumières", "Highlights");
        public string Clarity => S("Clarté (approximation)", "Clarity (approximation)");
        public string TipClarity => S("Courbe en S sur les tons moyens, pas du contraste local.", "An S-curve on the midtones, not local contrast.");
        public string Dehaze => S("Voile / Dehaze (approximation)", "Dehaze (approximation)");
        public string TipDehaze => S("Noirs plus profonds et couleurs plus vives, sans analyse d'image.", "Deeper blacks and livelier colours, with no image analysis.");
        public string NoteTonesLut => S("Lift, Gamma, Gain, les tons moyens et les LUT sont dans l'onglet 3D LUT.", "Lift, Gamma, Gain, midtones and LUTs live in the 3D LUT tab.");
        public string TargetDisplay => S("ÉCRAN CIBLÉ", "TARGET DISPLAY");
        public string NoteTargetDisplay => S("Tous les curseurs et les profils agissent sur cet écran uniquement. La saturation, elle, passe par Windows et touche tout le bureau.", "Every slider and preset acts on this display only. Saturation, however, goes through Windows and affects the whole desktop.");
        public string QuickActions => S("ACTIONS RAPIDES", "QUICK ACTIONS");
        public string ResetSettings => S("Réinitialiser les réglages", "Reset the settings");
        public string RestoreWindows => S("Restaurer Windows", "Restore Windows");
        public string TipRestoreWindows => S("Désactive les filtres et remet l'affichage d'origine", "Turns the filters off and puts the original display back");
        public string Preview => S("APERÇU", "PREVIEW");
        public string DragBar => S("glissez la barre", "drag the bar");
        public string Before => S("AVANT", "BEFORE");
        public string After => S("APRÈS", "AFTER");
        public string LoadShot => S("Charger ma propre capture", "Load my own screenshot");
        public string TipLoadShot => S("Choisissez une capture d'écran de votre jeu : l'aperçu avant / après s'applique dessus", "Pick a screenshot of your game: the before / after preview runs on it");
        public string TestPattern => S("Mire", "Pattern");
        public string TipTestPattern => S("Revenir à la mire de test intégrée", "Go back to the built-in test pattern");
        public string IdealRender => S("Rendu idéal (vraie LUT 3D)", "Ideal render (true 3D LUT)");
        public string LiftBlacks => S("Lift (noirs)", "Lift (blacks)");
        public string GammaMids => S("Gamma (tons moyens)", "Gamma (midtones)");
        public string GainWhites => S("Gain (blancs)", "Gain (whites)");
        public string Master => S("Maître", "Master");
        public string ResetGrade => S("Remettre Lift / Gamma / Gain à zéro", "Reset Lift / Gamma / Gain to zero");
        public string BalanceTones => S("Balance et tons", "Balance and tones");
        public string WbTemperature => S("Balance des blancs : température", "White balance: temperature");
        public string WbTint => S("Balance des blancs : teinte", "White balance: tint");
        public string Midtones => S("Tons moyens", "Midtones");
        public string SameAsHome => S("Ces curseurs sont les mêmes que sur la page Accueil.", "These sliders are the same ones as on the Home page.");
        public string LutCube => S("LUT .cube", ".cube LUT");
        public string LutStrength => S("Intensité de la LUT", "LUT strength");
        public string ImportCube => S("Importer .cube", "Import .cube");
        public string ExportBaked => S("Exporter avec mes réglages", "Export with my settings");
        public string TipExportBaked => S("Crée une LUT 3D 33³ contenant la LUT importée ET tous les réglages actuels", "Creates a 33³ 3D LUT containing the imported LUT AND all current settings");
        public string ExportFile => S("Exporter le fichier", "Export the file");
        public string RemoveFromDisplay => S("Retirer de cet écran", "Remove from this display");
        public string Delete => S("Supprimer", "Delete");
        public string DetectedDisplays => S("Écrans détectés", "Detected displays");
        public string FiltersOnThisDisplay => S("Filtres sur cet écran", "Filters on this display");
        public string DetectAgain => S("Détecter à nouveau", "Detect again");
        public string CopyToAll => S("Copier les réglages vers tous les écrans", "Copy the settings to every display");
        public string PerDisplaySettings => S("Réglages indépendants par écran", "Independent settings per display");
        public string NotePickDisplay => S("Sélectionnez un écran (ici ou en haut de la fenêtre) : tous les curseurs et profils agissent sur cet écran uniquement. La détection est automatique, y compris lors d'un branchement ou d'un changement de configuration.", "Pick a display (here or at the top of the window): every slider and preset acts on that display only. Detection is automatic, including when you plug something in or change your setup.");
        public string NoteSaturationGlobal => S("Limite : la courbe tonale (luminosité, contraste, gamma, exposition, ombres, hautes lumières, balance, RVB, LUT) est appliquée écran par écran. La saturation passe par l'API Windows Magnification, qui agit sur tout le bureau : c'est le réglage de l'écran principal qui est utilisé.", "Limit: the tone curve (brightness, contrast, gamma, exposure, shadows, highlights, balance, RGB, LUT) is applied display by display. Saturation goes through the Windows Magnification API, which acts on the whole desktop: the primary display's setting is the one used.");
        public string NoteEdid => S("L'écran MSI MAG 274CXF est sélectionné automatiquement au premier lancement s'il est reconnu par son nom EDID. Sinon, l'écran principal Windows est utilisé.", "The MSI MAG 274CXF display is selected automatically on first launch if its EDID name is recognised. Otherwise the Windows primary display is used.");
        public string SelectedProfile => S("Profil sélectionné", "Selected preset");
        public string ApplyToTarget => S("Appliquer à l'écran ciblé", "Apply to the target display");
        public string ApplyToAll => S("Appliquer à tous les écrans", "Apply to every display");
        public string Rename => S("Renommer", "Rename");
        public string UpdateWithCurrent => S("Mettre à jour avec les réglages actuels", "Update with the current settings");
        public string CreateImportExport => S("Créer, importer, exporter", "Create, import, export");
        public string NoteSaveAsNew => S("« Enregistrer comme nouveau » crée un profil à partir des réglages actuels de l'écran ciblé, avec le nom saisi ci-dessus. Les fichiers .tcprofile embarquent la LUT utilisée.", "“Save as new” creates a preset from the target display's current settings, under the name typed above. The .tcprofile files carry the LUT along with them.");
        public string SaveAsNew => S("Enregistrer comme nouveau", "Save as new");
        public string Import => S("Importer", "Import");
        public string Export => S("Exporter", "Export");
        public string RestoreFactory => S("Restaurer les profils d'usine", "Restore the factory presets");
        public string NoteFactoryProfiles => S("Les profils fournis (Jeu, Média, Désaturé, Froid, Chaud, Mode nuit) sont des points de départ raisonnables, pas des réglages officiels ni garantis plus performants. Ajustez-les à votre écran et à votre vue. Le raccourci « profil suivant » fait défiler cette liste sur l'écran ciblé.", "The bundled presets (Game, Media, Desaturated, Cool, Warm, Night) are sensible starting points, not official settings, and nothing guarantees they perform better. Adjust them to your display and your eyes. The “next preset” hotkey cycles through this list on the target display.");
        public string Language => S("Langue", "Language");
        public string NoteLanguage => S("Le nom des profils d'usine est fixé à leur création : changer de langue ne les renomme pas.", "Factory preset names are set when they are created: switching language does not rename them.");
        public string GlobalHotkeys => S("Raccourcis globaux", "Global hotkeys");
        public string NoteHotkeys => S("Cliquez dans un champ puis appuyez sur la combinaison voulue. Retour arrière efface le raccourci. Ctrl, Alt ou Maj sont requis, sauf pour F1 à F24.", "Click a field, then press the combination you want. Backspace clears it. Ctrl, Alt or Shift are required, except for F1 to F24.");
        public string HkToggle => S("Activer / désactiver les filtres", "Turn the filters on / off");
        public string HkNextProfile => S("Changer de profil (suivant)", "Switch preset (next)");
        public string HkOpen => S("Ouvrir l'application", "Open the application");
        public string Behaviour => S("Comportement", "Behaviour");
        public string MinimizeToTray => S("Fermer la fenêtre = réduire dans la zone de notification (les filtres restent actifs)", "Closing the window minimises to the notification area (the filters stay on)");
        public string StartupSoundOpt => S("Petit son à l'ouverture de l'application", "A small sound when the application opens");
        public string ReapplySeconds => S("Réappliquer les filtres toutes les N secondes (0 = jamais)", "Reapply the filters every N seconds (0 = never)");
        public string NoteReapply => S("Certains jeux ou pilotes réinitialisent la rampe gamma (au changement de fenêtre par exemple). Cette réapplication périodique la remet en place.", "Some games and drivers reset the gamma ramp (when you switch windows, for instance). This periodic reapply puts it back.");
        public string RestoreWindowsSettings => S("Restaurer les paramètres Windows", "Restore the Windows settings");
        public string RestoreOriginal => S("Restaurer l'état d'origine", "Restore the original state");
        public string LinearRamp => S("Rampe linéaire Windows", "Windows linear ramp");
        public string NoteRestore => S("« État d'origine » remet les rampes lues au lancement de l'application. « Rampe linéaire » impose la rampe neutre de Windows ; utile si un arrêt brutal a laissé des réglages en place. Si vous utilisez un profil ICC calibré, relancez ensuite son chargeur de calibrage. Quitter l'application restaure aussi l'affichage.", "“Original state” puts back the ramps read when the application started. “Linear ramp” forces the neutral Windows ramp; useful if a hard shutdown left settings in place. If you use a calibrated ICC profile, run its calibration loader afterwards. Quitting the application also restores the display.");
        public string CompatLimits => S("Compatibilité et limites", "Compatibility and limits");
        public string NoteMethod => S("Méthode : rampe gamma Windows par écran (SetDeviceGammaRamp, GDI) pour la courbe tonale, et effet couleur de l'API Magnification (MagSetFullscreenColorEffect) pour la saturation. Aucune capture de l'écran, aucun accès aux jeux, aucun pilote.", "Method: the Windows per-display gamma ramp (SetDeviceGammaRamp, GDI) for the tone curve, and the Magnification API colour effect (MagSetFullscreenColorEffect) for saturation. No screen capture, no access to games, no driver.");
        public string NoteWindowed => S("Jeux en fenêtré ou en plein écran fenêtré : la rampe et la saturation s'appliquent.", "Windowed or borderless fullscreen games: both the ramp and saturation apply.");
        public string NoteExclusive => S("Plein écran exclusif : l'effet Magnification (saturation) n'est pas appliqué, car le compositeur Windows est contourné. La rampe gamma est souvent conservée mais certains jeux ou pilotes l'ignorent ou la réinitialisent. À tester jeu par jeu ; aucune garantie.", "Exclusive fullscreen: the Magnification effect (saturation) is not applied, because the Windows compositor is bypassed. The gamma ramp usually survives, but some games and drivers ignore or reset it. Test it game by game; no guarantee.");
        public string NoteHdr => S("HDR : la rampe gamma peut être ignorée par Windows quand le HDR est activé. Utilisez cette application avec le HDR désactivé.", "HDR: Windows may ignore the gamma ramp when HDR is on. Use this application with HDR turned off.");
        public string NoteClarity => S("Clarté et Voile sont des approximations tonales. Une vraie clarté locale ou un vrai Dehaze exigent d'analyser l'image du jeu, ce que l'application s'interdit.", "Clarity and Dehaze are tonal approximations. Real local clarity or a real dehaze would require analysing the game's image, which this application refuses to do.");
        public string NoteLut3d => S("LUT 3D : appliquée à l'écran par projection sur l'axe gris (courbe par canal). Les corrections qui dépendent de la combinaison des couleurs ne sont pas rendues à l'écran. Une LUT 1D est appliquée fidèlement. L'aperçu idéal et l'export conservent la LUT complète.", "3D LUT: applied to the display by projection onto the grey axis (a per-channel curve). Corrections that depend on how colours combine are not rendered on screen. A 1D LUT is applied faithfully. The ideal preview and the export keep the full LUT.");
        public string NoteExtremeRamp => S("Windows et certains pilotes refusent les rampes trop extrêmes : l'application atténue alors automatiquement et l'indique dans l'état de l'écran.", "Windows and some drivers refuse ramps that are too extreme: the application then softens them automatically and says so in the display's status.");
        public string NoteConflicts => S("Conflits possibles : Night Light, vibrance numérique NVIDIA ou AMD, et autres outils de calibrage écrivent aussi la rampe gamma.", "Possible conflicts: Night light, NVIDIA or AMD digital vibrance, and other calibration tools write to the same gamma ramp.");
        public string NoteAntiCheat => S("Anti-triche : l'application n'injecte rien et ne lit aucun jeu, mais elle ne peut pas garantir la politique de chaque éditeur. Vérifiez-la pour vos jeux.", "Anti-cheat: the application injects nothing and reads no game, but it cannot guarantee every publisher's policy. Check it for the games you play.");
        public string SliderResetTip => S("Double-clic : remettre la valeur par défaut", "Double-click: back to the default value");
        public string SplashSub => S("Détection des écrans et préparation des filtres", "Detecting displays and preparing the filters");
        public string Ready => S("Prêt", "Ready");
        public string NoDisplay => S("Aucun écran", "No display");
        public string NoDisplaySelected => S("Aucun écran sélectionné", "No display selected");
        public string FiltersEnabled => S("Filtres activés", "Filters on");
        public string FiltersDisabled => S("Filtres désactivés", "Filters off");
        public string NoLutSelected => S("Aucune LUT sélectionnée.", "No LUT selected.");
        public string StDisplayReset => S("Réglages de l'écran remis à zéro", "Display settings reset to zero");
        public string StBasicReset => S("Section Basique remise à zéro", "Basic section reset to zero");
        public string StColourReset => S("Section Couleur remise à zéro", "Colour section reset to zero");
        public string StTonesReset => S("Section Tons remise à zéro", "Tones section reset to zero");
        public string StGradeReset => S("Lift / Gamma / Gain remis à zéro", "Lift / Gamma / Gain reset to zero");
        public string StBackToPattern => S("Aperçu : retour à la mire de test intégrée", "Preview: back to the built-in test pattern");
        public string StRestoredOriginal => S("Rampes d'origine restaurées, saturation neutralisée, filtres désactivés", "Original ramps restored, saturation neutralised, filters turned off");
        public string StRestoredLinear => S("Rampes linéaires Windows rétablies (si vous utilisez un calibrage ICC, relancez son chargeur)", "Windows linear ramps restored (if you use an ICC calibration, run its loader again)");
        public string StCopiedToAll => S("Réglages copiés vers tous les écrans", "Settings copied to every display");
        public string StProfileRenamed => S("Profil renommé", "Preset renamed");
        public string StProfileDeleted => S("Profil supprimé", "Preset deleted");
        public string StFactoryAlready => S("Les profils d'usine sont déjà présents", "The factory presets are already there");
        public string StLutRemoved => S("LUT retirée de cet écran", "LUT removed from this display");
        public string StLutDeleted => S("LUT supprimée", "LUT deleted");
        public string StDisplaysChanged => S("Configuration d'écrans modifiée : détection relancée", "Display setup changed: detection restarted");
        public string StProfileExported => S("Profil exporté (LUT incluse si présente)", "Preset exported (LUT included if present)");
        public string StLutBaked => S("LUT 3D 33³ exportée : tous les réglages actuels (et la LUT importée) y sont intégrés", "33³ 3D LUT exported: every current setting (and the imported LUT) is baked into it");
        public string StLutCopied => S("LUT exportée (copie du fichier original)", "LUT exported (a copy of the original file)");
        public string StUnclean => S("Le dernier arrêt n'était pas propre : les rampes gamma de référence ont été réinitialisées.", "The last shutdown was not clean: the reference gamma ramps have been reset.");
        public string HkToggleShort => S("activer/désactiver", "turn on/off");
        public string HkNextShort => S("profil suivant", "next preset");
        public string HkOpenShort => S("ouvrir l'application", "open the application");
        public string HkUnavailable => S("Raccourci indisponible (déjà pris par une autre application ?) : ", "Hotkey unavailable (already taken by another application?): ");
        public string HkUnavailablePrefix => S("Raccourci indisponible", "Hotkey unavailable");
        public string HkSaved => S("Raccourci enregistré : ", "Hotkey saved: ");
        public string DlgTitle => S("Color Vision", "Color Vision");
        public string DlgAlreadyRunning => S("Color Vision est déjà lancé (voir la zone de notification).", "Color Vision is already running (see the notification area).");
        public string DlgUnexpected => S("Erreur inattendue. Les réglages d'affichage ont été restaurés.", "Unexpected error. Your display settings have been restored.");
        public string DlgImportFailed => S("Import impossible", "Import failed");
        public string DlgExportFailed => S("Export impossible", "Export failed");
        public string DlgUnreadableImage => S("Image illisible :", "Unreadable image:");
        public string DlgEmptyProfile => S("Profil vide.", "Empty preset.");
        public string TrayOpen => S("Ouvrir Color Vision", "Open Color Vision");
        public string TrayToggle => S("Activer / désactiver les filtres", "Turn the filters on / off");
        public string TrayQuit => S("Quitter (restaure l'affichage)", "Quit (restores the display)");
        public string FilterImages => S("Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Tous les fichiers (*.*)|*.*", "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|All files (*.*)|*.*");
        public string FilterProfileOpen => S("Profil Color Vision (*.tcprofile;*.json)|*.tcprofile;*.json", "Color Vision preset (*.tcprofile;*.json)|*.tcprofile;*.json");
        public string FilterProfileSave => S("Profil Color Vision (*.tcprofile)|*.tcprofile", "Color Vision preset (*.tcprofile)|*.tcprofile");
        public string LutExportTitle => S("Color Vision export", "Color Vision export");
        public string PreviewNotePattern => S("Mire de test intégrée, calculée par l'application. Ce n'est pas une capture en direct de votre écran ni d'un jeu.", "Built-in test pattern, computed by the application. It is not a live capture of your screen or of a game.");
        public string ProfGame => S("Jeu", "Game");
        public string ProfGameDesc => S("Couleurs très marquées et ombres relevées : le décor ressort, les silhouettes se détachent.", "Strongly boosted colours and lifted shadows: the scenery pops and silhouettes stand out.");
        public string ProfMedia => S("Média", "Media");
        public string ProfMediaDesc => S("Films et vidéos : couleurs un peu plus riches, hautes lumières retenues, noirs préservés.", "Films and video: slightly richer colours, restrained highlights, blacks preserved.");
        public string ProfFlat => S("Désaturé", "Desaturated");
        public string ProfFlatDesc => S("Presque noir et blanc : il ne reste qu'un soupçon de couleur.", "Almost black and white: only a hint of colour is left.");
        public string ProfCool => S("Froid", "Cool");
        public string ProfCoolDesc => S("Blancs tirés vers le bleu, sans perdre de luminosité.", "Whites pulled towards blue, without losing brightness.");
        public string ProfWarm => S("Chaud", "Warm");
        public string ProfWarmDesc => S("Blancs tirés vers l'orange, sans perdre de luminosité.", "Whites pulled towards orange, without losing brightness.");
        public string ProfNight => S("Mode nuit", "Night");
        public string ProfNightDesc => S("Pour le soir : nettement plus chaud, moins lumineux, hautes lumières adoucies.", "For the evening: clearly warmer, less bright, highlights softened.");
        public string StatusNotApplied => S("Non appliqué", "Not applied");
        public string HkNone => S("Non défini", "Not set");
        public string KeyShift => S("Maj", "Shift");
        public string StFiltersOffDisplay => S("Filtres désactivés pour cet écran", "Filters off for this display");
        public string StFiltersOffGlobal => S("Filtres désactivés (global)", "Filters off (global)");
        public string StRestoreRefused => S(" (restauration refusée par Windows)", " (restore refused by Windows)");
        public string StRampRestored => S("Rampe d'origine restaurée", "Original ramp restored");
        public string StRampLinear => S("Rampe linéaire Windows", "Windows linear ramp");
        public string StApplied => S("Appliqué", "Applied");
        public string ErrGdi => S("Impossible d'ouvrir l'écran (contexte GDI).", "Cannot open the display (GDI context).");
        public string ErrRampRefused => S("Windows ou le pilote a refusé la rampe gamma.", "Windows or the driver refused the gamma ramp.");
        public string HintHotkeyMods => S("Ajoutez Ctrl, Alt ou Maj à la touche (sauf pour F1 à F24).", "Add Ctrl, Alt or Shift to the key (except for F1 to F24).");
        public string PrimaryPrefix => S("Principal · ", "Primary · ");
        public string ToggleLabel => S("Activer ou désactiver :", "Turn on or off:");

        public string StProfileCreated(string name) => _lang == "en" ? $"Preset \u201c{name}\u201d created from the current display" : $"Profil « {name} » créé à partir de l'écran actuel";
        public string StProfileUpdated(string name) => _lang == "en" ? $"Preset \u201c{name}\u201d updated with the current settings" : $"Profil « {name} » mis à jour avec les réglages actuels";
        public string StProfileAppliedAll(string name) => _lang == "en" ? $"Preset \u201c{name}\u201d applied to every display" : $"Profil « {name} » appliqué à tous les écrans";
        public string StProfileApplied(string name, string display) => _lang == "en" ? $"Preset \u201c{name}\u201d applied to {display}" : $"Profil « {name} » appliqué à {display}";
        public string AskDeleteProfile(string name) => _lang == "en" ? $"Delete the preset \u201c{name}\u201d?" : $"Supprimer le profil « {name} » ?";
        public string AskDeleteLut(string file) => _lang == "en" ? $"Remove \u201c{file}\u201d from the library?" : $"Supprimer « {file} » de la bibliothèque ?";
        public string StFactoryRestored(int n) => _lang == "en" ? $"{n} factory preset(s) restored" : $"{n} profil(s) d'usine restauré(s)";
        public string StProfilesImported(int n) => _lang == "en" ? $"{n} preset(s) imported" : $"{n} profil(s) importé(s)";
        public string StDisplaysDetected(int n) => _lang == "en" ? $"{n} display(s) detected" : $"{n} écran(s) détecté(s)";
        public string StLutImported(string name) => _lang == "en" ? $"LUT imported and selected: {name}" : $"LUT importée et sélectionnée : {name}";
        public string StPreviewImage(string file) => _lang == "en" ? $"Preview computed on your image: {file}" : $"Aperçu calculé sur votre image : {file}";
        public string PreviewNoteImage(string file) => _lang == "en" ? $"Your image: {file}. The same maths used on screen is applied to it; this is not a live capture." : $"Votre image : {file}. Les mêmes calculs qu'à l'écran lui sont appliqués ; ce n'est pas une capture en direct.";
        public string ProfileCreatedOn(string date) => _lang == "en" ? $"Created on {date}" : $"Créé le {date}";
        public string DlgImportFailedFile(string file, string msg) => _lang == "en" ? $"Import failed: {file}\n{msg}" : $"Import impossible : {file}\n{msg}";
        public string DlgInvalidLut(string file, string msg) => _lang == "en" ? $"Invalid LUT: {file}\n{msg}" : $"LUT invalide : {file}\n{msg}";
        public string LutInfo3d(string file, int size) => _lang == "en" ? $"{file} · 3D {size}³ · applied to the display by projection onto the grey axis. Colour interactions inside the LUT are not rendered; the \u201cideal\u201d preview and the export keep them." : $"{file} · 3D {size}³ · appliquée à l'écran par projection sur l'axe gris. Les interactions entre couleurs de la LUT ne sont pas rendues ; l'aperçu « idéal » et l'export les conservent.";
        public string LutInfo1d(string file, int size) => _lang == "en" ? $"{file} · 1D {size} points · applied faithfully, channel by channel." : $"{file} · 1D {size} points · appliquée fidèlement canal par canal.";
        public string LutMissing(string file) => _lang == "en" ? $"{file}: file missing or unreadable." : $"{file} : fichier absent ou illisible.";
        public string StAppliedPartial(double pct) => _lang == "en" ? $"Applied at {pct:F0}% (Windows/driver limit)" : $"Appliqué à {pct:F0} % (limite Windows/pilote)";
        public string ErrCubeLine(int line, string text) => _lang == "en" ? $"Line {line} is invalid: \"{text}\"" : $"Ligne {line} invalide : \"{text}\"";
        public string ErrCubeValue(int line, string text) => _lang == "en" ? $"Line {line}: value is not a number \"{text}\"" : $"Ligne {line} : valeur non numérique \"{text}\"";
        public string ErrCubeCount(int read, int expected) => _lang == "en" ? $"Wrong number of values: {read} entries read, {expected} expected." : $"Nombre de valeurs incorrect : {read} entrées lues, {expected} attendues.";
        public string ProfileDefaultName(int n) => _lang == "en" ? $"Preset {n}" : $"Profil {n}";

        // ---------------- Viseur superposé ----------------
        public string TabCrosshair => S("VISEUR", "CROSSHAIR");
        public string ChTitle => S("VISEUR SUPERPOSÉ", "SCREEN CROSSHAIR");
        public string ChEnable => S("Afficher le viseur", "Show the crosshair");
        public string ChShape => S("FORME", "SHAPE");
        public string ChCross => S("Croix", "Cross");
        public string ChCrossDot => S("Croix + point", "Cross + dot");
        public string ChDot => S("Point", "Dot");
        public string ChCircle => S("Cercle", "Circle");
        public string ChCircleDot => S("Cercle + point", "Circle + dot");
        public string ChT => S("Té", "T-shape");
        public string ChX => S("Croix en X", "X-shape");
        public string ChHollow => S("Croix creuse", "Hollow cross");
        public string ChHollowDot => S("Croix creuse + point", "Hollow cross + dot");
        public string ChGeometry => S("DIMENSIONS", "DIMENSIONS");
        public string ChSize => S("Longueur des branches", "Branch length");
        public string ChThickness => S("Épaisseur du trait", "Line thickness");
        public string ChGap => S("Vide au centre", "Centre gap");
        public string ChDotSize => S("Diamètre du point", "Dot diameter");
        public string ChLook => S("APPARENCE", "APPEARANCE");
        public string ChColour => S("Couleur", "Colour");
        public string ChOpacity => S("Opacité", "Opacity");
        public string ChOutline => S("Contour noir (visible sur fond clair)", "Black outline (stays visible on light backgrounds)");
        public string ChPlacement => S("PLACEMENT", "PLACEMENT");
        public string ChOffsetX => S("Décalage horizontal", "Horizontal offset");
        public string ChOffsetY => S("Décalage vertical", "Vertical offset");
        public string ChWhere => S("SUR QUEL ÉCRAN", "WHICH DISPLAY");
        public string ChTargetPrimary => S("Écran principal", "Primary display");
        public string ChTargetSelected => S("Écran ciblé", "Target display");
        public string ChTargetAll => S("Tous les écrans", "All displays");
        public string ChPreview => S("APERÇU À TAILLE RÉELLE", "ACTUAL-SIZE PREVIEW");
        public string ChReset => S("Réinitialiser le viseur", "Reset the crosshair");
        public string ChCentre => S("Remettre au centre", "Back to centre");
        public string ChHotkey => S("Afficher / masquer le viseur", "Show / hide the crosshair");
        public string ChHotkeyShort => S("viseur", "crosshair");
        public string ChHexHint => S("Code couleur, par exemple #22D3EE", "Colour code, for example #22D3EE");
        public string ChTipSwatch => S("Couleur prédéfinie", "Preset colour");
        public string ChNotes => S("CE QU'IL FAUT SAVOIR", "WHAT YOU SHOULD KNOW");
        public string NoteChMethod => S("Le viseur est une fenêtre transparente posée au-dessus de l'écran. Rien n'est injecté dans un jeu et aucun fichier de jeu n'est modifié. La souris le traverse : il n'empêche aucun clic.", "The crosshair is a transparent window placed on top of the screen. Nothing is injected into a game and no game file is modified. The mouse passes straight through it, so it blocks no clicks.");
        public string NoteChFullscreen => S("En plein écran exclusif, le viseur n'apparaît pas : le jeu reprend la main sur l'affichage. Mettez le jeu en fenêtré sans bordure.", "In exclusive fullscreen the crosshair does not appear: the game takes over the display. Set the game to borderless windowed instead.");
        public string NoteChColour => S("Les filtres couleur de l'application s'appliquent à tout l'écran, donc aussi au viseur. Sa couleur réelle peut différer de celle choisie ici.", "The app's colour filters apply to the whole screen, so they also apply to the crosshair. Its real colour may differ from the one picked here.");
        public string NoteChFair => S("Dans un jeu en ligne, un viseur ajouté peut être interdit par le règlement, surtout si le jeu n'en affiche pas lui-même. Vérifiez avant de l'utiliser en compétition.", "In an online game an added crosshair may be against the rules, especially if the game shows none of its own. Check before using it in competitive play.");
        public string NoteChOff => S("Viseur éteint : aucune fenêtre n'est créée et aucun minuteur ne tourne.", "Crosshair off: no window is created and no timer runs.");
        public string StCrosshairOn => S("Viseur affiché", "Crosshair shown");
        public string StCrosshairOff => S("Viseur masqué", "Crosshair hidden");
        public string StCrosshairPreset(string name) => _lang == "en" ? $"Crosshair: {name}" : $"Viseur : {name}";
        public string StCrosshairReset => S("Viseur réinitialisé", "Crosshair reset");

        // ---------------- Profil local ----------------
        public string ProfTitle => S("MON PROFIL", "MY PROFILE");
        public string ProfName => S("Pseudo", "Username");
        public string ProfNamePlaceholder => S("Ton pseudo", "Your username");
        public string ProfPhoto => S("Photo de profil", "Profile picture");
        public string ProfChange => S("Choisir une photo", "Choose a picture");
        public string ProfRemove => S("Retirer la photo", "Remove the picture");
        public string ProfSave => S("Enregistrer", "Save");
        public string ProfCancel => S("Annuler", "Cancel");
        public string ProfOpen => S("Ouvrir mon profil", "Open my profile");
        public string ProfAnonymous => S("Pas encore de pseudo", "No username yet");
        public string ProfFilter => S("Images (*.png;*.jpg;*.jpeg;*.bmp;*.webp)|*.png;*.jpg;*.jpeg;*.bmp;*.webp", "Images (*.png;*.jpg;*.jpeg;*.bmp;*.webp)|*.png;*.jpg;*.jpeg;*.bmp;*.webp");
        public string ProfNoteLocal => S("Ce profil reste sur ton ordinateur. Il n'y a ni compte, ni serveur, ni envoi de données : le pseudo et la photo sont enregistrés dans le dossier de l'application.", "This profile stays on your computer. There is no account, no server and nothing is sent anywhere: the username and the picture are saved in the application folder.");
        public string ProfNoteCrop => S("La photo est recadrée au carré depuis son centre et réduite à 160 pixels.", "The picture is cropped square from its centre and scaled down to 160 pixels.");
        public string StProfSaved => S("Profil enregistré", "Profile saved");
        public string StProfPhotoFailed => S("Image illisible, photo inchangée", "Unreadable image, picture unchanged");

        public string StCrosshairCentred => S("Viseur recentré", "Crosshair re-centred");

        // ---------------- Résolution d'écran ----------------
        public string ResTitle => S("ÉCRAN", "DISPLAY");
        public string ResCurrent => S("Mode actuel", "Current mode");
        public string ResSubtitle => S("Change la résolution et la fréquence (Hz) de ton écran, directement via Windows.",
                                        "Change your display's resolution and refresh rate (Hz), straight through Windows.");
        public string ResLabelScreen => S("ÉCRAN", "DISPLAY");
        public string ResLabelResolution => S("RÉSOLUTION", "RESOLUTION");
        public string ResLabelRate => S("FRÉQUENCE (Hz)", "REFRESH RATE (Hz)");
        public string ResCurrentLine(int w, int h, int hz) => _lang == "en"
            ? $"Current: {w} × {h} at {hz} Hz"
            : $"Actuel : {w} × {h} à {hz} Hz";
        public string ResHint => S("Si l'image devient illisible, ne touche à rien : la résolution précédente revient toute seule au bout de 15 secondes.",
                                   "If the picture becomes unreadable, do nothing: the previous resolution comes back on its own after 15 seconds.");
        public string ResChoose => S("DÉFINITIONS DISPONIBLES", "AVAILABLE RESOLUTIONS");
        public string ResRates => S("FRÉQUENCES POUR CETTE DÉFINITION", "REFRESH RATES FOR THIS RESOLUTION");
        public string ResApply => S("Appliquer", "Apply");
        public string ResBack => S("Revenir à la résolution de départ", "Back to the starting resolution");
        public string ResReload => S("Relire la liste", "Reload the list");
        public string ResBadgeCurrent => S("actuel", "current");
        public string ResBadgeMax => S("maximale", "maximum");
        public string ResKeepTitle => S("Garder cette résolution ?", "Keep this resolution?");
        public string ResKeep => S("Garder", "Keep");
        public string ResKeepHint => S("Si tu ne vois rien ou si l'image est illisible, ne touche à rien : la résolution précédente revient toute seule à la fin du compte à rebours.", "If you see nothing, or the picture is unreadable, do nothing: the previous resolution comes back on its own when the countdown ends.");
        public string ResNoteMethod => S("Le changement passe par ChangeDisplaySettingsEx, l'API de Windows. C'est la même chose que par les Paramètres d'affichage, écran par écran.", "The change goes through ChangeDisplaySettingsEx, the Windows API. It is the same thing as using Display settings, display by display.");
        public string ResNoteSafety => S("Chaque mode est vérifié avant d'être appliqué, puis un compte à rebours de 15 secondes revient en arrière si tu ne confirmes pas. Tu ne peux pas rester bloqué sur un écran noir.", "Every mode is checked before being applied, then a 15-second countdown reverts it if you do not confirm. You cannot end up stuck on a black screen.");
        public string ResNoteSide => S("Changer de résolution réinitialise souvent la rampe gamma : les filtres sont réappliqués juste après, et le viseur est replacé.", "Changing resolution often resets the gamma ramp: the filters are re-applied right after, and the crosshair is repositioned.");
        public string ResNoteList => S("La liste vient du pilote de la carte graphique. Un mode listé n'est pas toujours confortable pour la dalle : l'image peut être étirée ou floue.", "The list comes from the graphics driver. A listed mode is not always comfortable for the panel: the picture can be stretched or blurry.");
        public string ResNone => S("Aucun mode lisible pour cet écran.", "No readable mode for this display.");
        public string ResRevertIn(int s) => _lang == "en" ? $"Revert ({s} s)" : $"Revenir en arrière ({s} s)";
        public string StResApplied(string mode, string display) => _lang == "en"
            ? $"Resolution applied: {mode} on {display}"
            : $"Résolution appliquée : {mode} sur {display}";
        public string StResReverted => S("Résolution précédente rétablie", "Previous resolution restored");
        public string StResRefused(string why) => _lang == "en" ? $"Mode refused: {why}" : $"Mode refusé : {why}";
        public string StResUnchanged => S("C'est déjà la résolution actuelle", "That is already the current resolution");
        public string ResErrRestart => S("Windows demande un redémarrage pour ce mode", "Windows asks for a restart for this mode");
        public string ResErrBadMode => S("ce mode n'est pas accepté par l'écran", "this mode is not accepted by the display");
        public string ResErrFailed => S("le pilote a refusé le changement", "the driver refused the change");
        public string ResErrOther => S("refus de Windows", "refused by Windows");

        // ---------------- Viseurs tout prêts ----------------
        public string ChPresets => S("VISEURS TOUT PRÊTS", "READY-MADE CROSSHAIRS");
        public string ChPresetsHint => S("Un clic applique l'allure. L'écran ciblé et le décalage ne changent pas.", "One click applies the look. The target display and the offset are left alone.");
        public string ChPresetCustom => S("Réglage personnalisé", "Custom setting");
        public string PreClassic => S("Classique", "Classic");
        public string PreClassicSub => S("Simple & Efficace", "Simple & Effective");
        public string PreMinimal => S("Minimaliste", "Minimal");
        public string PreMinimalSub => S("Clean", "Clean");
        public string PreTurquoise => S("Turquoise", "Turquoise");
        public string PreTurquoiseSub => S("Moderne", "Modern");
        public string PreGreen => S("Vert Fluo", "Neon Green");
        public string PreGreenSub => S("Visibilité Max", "Max Visibility");
        public string PreRed => S("Rouge", "Red");
        public string PreRedSub => S("Agressif", "Aggressive");
        public string PrePurple => S("Violet", "Purple");
        public string PrePurpleSub => S("Stylé", "Stylish");
        public string PreOutlined => S("Contour", "Contour");
        public string PreOutlinedSub => S("Précis", "Precise");
        public string PreThick => S("Épais", "Thick");
        public string PreThickSub => S("Impact", "Impact");
        public string PreBigOutline => S("Outline", "Outline");
        public string PreBigOutlineSub => S("Unique", "Unique");
        public string PreYellow => S("Jaune", "Yellow");
        public string PreYellowSub => S("Ultra Visible", "Ultra Visible");
    }
}
