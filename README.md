# BrushSizeSlider

Plugin pour Paint.NET 5.2+ qui ajoute un slider de taille de pinceau dans la barre d'outils, juste après la combobox « Taille du pinceau », synchronisé dans les deux sens.

- Échelle logarithmique de 1 à 2000 (précis sur les petites tailles), valeurs entières.
- Molette sur le slider : ±10 % environ ; Ctrl + molette : ±1.
- Reste synchronisé avec la combobox, les boutons ±, les raccourcis `[` `]`, etc.
- Apparaît et disparaît avec la combobox selon l'outil choisi.

## Fonctionnement

Paint.NET instancie au démarrage toutes les fabriques de plugins FileType. Le plugin en déclare une qui ne fournit **aucun** format (il n'apparaît donc nulle part), et s'en sert pour lancer l'injection :

1. attend que la fenêtre principale existe ;
2. cherche la barre d'outils contenant l'élément nommé `brushSizeComboBox` ;
3. insère le slider juste après `brushSizeIncButton` ;
4. synchronise le slider avec le **texte** de la combobox (Paint.NET se charge de valider la valeur et de mettre à jour son réglage interne).

Aucun fichier de Paint.NET n'est modifié et aucun type interne n'est utilisé : seule l'API WinForms publique et le nom `brushSizeComboBox` comptent. Si une mise à jour casse ça, le slider n'apparaît simplement pas (rien ne plante). Journal : `%TEMP%\BrushSizeSlider.log`.

## Compilation

Nécessite le SDK .NET 11 et une copie de Paint.NET pour les références (par défaut `..\..\paint.net.5.2.1.portable.x64`, modifiable via `PdnDir`) :

```
dotnet build src/BrushSizeSlider -c Release -p:PdnDir="C:\Program Files\Paint.NET"
```

## Installation

Copier `BrushSizeSlider.dll` dans :

- version installée : `Documents\paint.net App Files\FileTypes\` (survit aux mises à jour) ;
- version portable : le dossier `FileTypes\` à côté de `paintdotnet.exe`.

Puis redémarrer Paint.NET.
