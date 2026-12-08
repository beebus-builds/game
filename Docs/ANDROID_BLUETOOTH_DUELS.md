# Android Bluetooth Duels

The Android build includes a Bluetooth Classic RFCOMM lobby bridge. Its Java source lives in `Assets/AndroidPlugins` and is enabled for Android through its Unity plug-in importer settings.

## First-time device setup
1. Install the same game build on each Android phone.
2. Turn on Bluetooth on both phones.
3. Pair the phones in Android Settings > Bluetooth. The game intentionally uses the system pairing screen/settings rather than silently pairing devices.
4. On the host phone, open Duels and choose Bluetooth > Host.
5. On the joining phone, refresh paired devices and select the host phone.

Bluetooth Duels are local and do not use Unity Authentication, Relay, Wi-Fi, or mobile data. The current bridge provides direct host/client socket connectivity and a small message channel for future race-state replication. It is not yet a complete synchronized multiplayer race: car authority, movement snapshots, lap timing, race start, and results still need to be wired into the race simulation.

## Android permissions
The Android manifest declares Bluetooth permissions for Android 11 and earlier and the runtime BLUETOOTH_CONNECT / BLUETOOTH_SCAN permissions for Android 12+. The first use prompts for Nearby Devices access.

## Current limitations
- Android only; desktop and iOS are not supported by this bridge.
- RFCOMM requires devices to be paired before joining.
- One host accepts up to nine remote peers (ten devices total), but Bluetooth chipset limits, throughput, and stability must be measured on real devices before advertising a 10-player target.
- Android Bluetooth Classic may be unavailable on some devices; the lobby reports unsupported hardware rather than falling back silently.
