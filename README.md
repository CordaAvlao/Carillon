# Carillon

**Alarms and an hourly chime for Android.**

Carillon rings at the times you choose, or once every hour within a time range. It is written with .NET MAUI and started as a port of a Windows tool. The interface is in French.

## Features

- Alarms with their own time, days, name, sound and volume
- Hourly chime between two hours, including ranges that cross midnight
- Each sound plays once, with no endless ringing
- Turn any entry on or off straight from the list
- Twelve built-in sounds, or your own audio file for alarms (mp3, m4a, aac, ogg, wav, flac)

- Duplicate chimes are refused
- Alarms are restored after a reboot
- Optionally follow the phone's volume and silent mode

## Screenshots

| List | Alarm | Hourly chime |
|---|---|---|
| ![List of alarms and chimes](screenshots/liste.png) | ![Alarm settings](screenshots/reglage-alarme.png) | ![Hourly chime settings](screenshots/reglage-carillon.png) |

## Installation

1. Download the APK from the Releases page.
2. Open it on your phone and allow installation from this source.
3. Accept notifications on first launch.


Requires Android 7.0 or later. Tested on a POCO F1 running LineageOS (Android 15).

## Usage

- Tap **AJOUTER**, pick **Alarme** or **Carillon**, set it up, then tap **ENREGISTRER**.
- Tap a card to edit or delete it.
- Use **TESTER** to hear the sound and adjust its volume.
- The gear icon holds the volume and silent mode option.

To build from source you need the .NET 10 SDK, the `maui-android` workload, the Android SDK and JDK 17:

```
dotnet build AlarmTray.MAUI.csproj -f net10.0-android
```

## Why this project exists


A simple hourly chime, with alarms in the same place, and no account or advertising.

## Tech Stack

C#, .NET 10, .NET MAUI, Android AlarmManager and a foreground service.

## Project Structure

```
Models/              alarm model and scheduling rules
Platforms/Android/   receivers, ringing service, volume handling
Services/            storage and settings
Helpers/             built-in sound generation
*.xaml               screens
```


## Roadmap

- English interface
- Readable names for the built-in sounds
- More device testing

## Contributing

Open an issue to describe the problem or idea, then send a focused pull request.

## Support the project

If you enjoy this project and want to support future development:

https://www.paypal.com/ncp/payment/NPGMPUL9N9TFQ


Your support helps improve the project and maintain future updates.

## License

MIT, see [LICENSE](LICENSE). The bundled Open Sans fonts keep their own license.

## Author

CordaAvlao

---


## 🇫🇷 Version Française

**Des alarmes et un carillon horaire pour Android.**

Carillon sonne aux heures de votre choix, ou à chaque heure dans une plage donnée. Écrite avec .NET MAUI, l'application est née du portage d'un outil Windows. L'interface est en français.

### Fonctions

- Alarmes avec leur heure, leurs jours, leur nom, leur son et leur volume
- Carillon horaire entre deux heures, y compris à cheval sur minuit
- Chaque son est joué une seule fois, sans sonnerie sans fin
- Activation et désactivation directement depuis la liste
- Douze sons fournis, ou votre propre fichier pour les alarmes (mp3, m4a, aac, ogg, wav, flac)
- Les carillons en double sont refusés

- Les alarmes sont rétablies après un redémarrage
- En option, respect du volume et du mode silencieux du téléphone

### Captures d'écran

| Liste | Alarme | Carillon |
|---|---|---|
| ![Liste des alarmes et carillons](screenshots/liste.png) | ![Réglage d'une alarme](screenshots/reglage-alarme.png) | ![Réglage du carillon](screenshots/reglage-carillon.png) |

### Installation

1. Téléchargez l'APK depuis la page Releases.
2. Ouvrez-le sur le téléphone et autorisez l'installation depuis cette source.
3. Acceptez les notifications au premier lancement.

Android 7.0 ou plus. Testée sur un POCO F1 sous LineageOS (Android 15).


### Utilisation

- Touchez **AJOUTER**, choisissez **Alarme** ou **Carillon**, réglez, puis **ENREGISTRER**.
- Touchez une carte pour la modifier ou la supprimer.
- **TESTER** permet d'écouter le son et de régler son volume.
- La roue dentée donne accès à l'option de volume et de mode silencieux.

Pour compiler, il faut le SDK .NET 10, le workload `maui-android`, le SDK Android et le JDK 17 :

```
dotnet build AlarmTray.MAUI.csproj -f net10.0-android
```

### Pourquoi ce projet


Un carillon horaire simple, avec les alarmes au même endroit, sans compte ni publicité.

### Technologies

C#, .NET 10, .NET MAUI, AlarmManager d'Android et un service au premier plan.

### Structure du projet

```
Models/              modèle et règles de planification
Platforms/Android/   receivers, service de sonnerie, volume
Services/            stockage et réglages
Helpers/             génération des sons fournis
*.xaml               écrans
```


### Feuille de route

- Interface en anglais
- Noms plus lisibles pour les sons fournis
- Essais sur d'autres appareils

### Contribuer

Ouvrez une issue pour décrire le problème ou l'idée, puis proposez une pull request ciblée.

### Support the project

If you enjoy this project and want to support future development:

https://www.paypal.com/ncp/payment/NPGMPUL9N9TFQ


Your support helps improve the project and maintain future updates.

### Licence

MIT, voir [LICENSE](LICENSE). Les polices Open Sans fournies gardent leur propre licence.

### Auteur

CordaAvlao
