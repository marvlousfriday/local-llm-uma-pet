# Uma Pet · Menu guide

Right-click the pet and choose **Menu**, or click its Windows notification area icon. If the icon is hidden, expand the arrow near the clock.

- **English / 中文** switches the menu, character labels and chat controls immediately. The choice is stored beside the app in menu-language.txt. Replies remain in Chinese with Japanese speech.
- **Model** opens a submenu of models installed in Ollama. Click a name to use it on your next message without clearing the conversation. If the list is unavailable, start Ollama and click **Refresh models**.
- **Character** shows characters with a persona file, config.txt and Actions/idle.png. This release includes nine personas. Move obsolete persona files out of the app folder when upgrading. The pink check marks the active one. Choosing another character asks for confirmation, then restarts the pet and clears the chat. Missing voice weights leave text chat available.
- **More** lets you switch straight movement, and control hotspots, gravity, click-through and animated exit. If click-through prevents clicking the pet, use the tray icon.
- **Restart** restarts the pet. **Exit** closes the app. The × button closes only the menu.

Left-click feedback pauses during speech. Right-click opens chat silently. Set CLICK_SOUNDS_ENABLED = false in config.txt to mute clicks. Automatic sounds use ACTION_SOUNDS_ENABLED separately.

## Building the Windows app

Use Git and the .NET Framework 4.8 Developer Pack. If the Developer Pack is missing, extract Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3 into pet/tools/net48 (build/.NETFramework/v4.8). From the repository root, clone the v4.3 upstream source into pet/src43 and run the preparation script once.

```powershell
git clone --branch v4.3 --depth 1 https://github.com/Kritzkingvoid/Desktop_Gremlin.git pet/src43
.\pet\prepare.ps1
```

Build the patched Desktop_Gremlin project in Visual Studio with the .NET desktop workload in Release mode. Alternatively, put Roslyn csc.exe and its dependencies in pet/tools/roslyn/tools and run pet/build.bat. Extract the upstream v4.0 base release. Merge Sounds and SpriteSheet/Gremlins from v4.1, v4.2 and v4.3 Tamamo in order, keeping your existing executable and configuration until deployment. Set STRAIGHT_LINE = false in config.txt. Back up your executable, configuration, glossary and personas. Exit the pet, then copy the new DesktopGremlin.exe and all files from pet/personas into the folder containing config.txt, Sounds and SpriteSheet. The default model is qwen3:8b. Select any installed model in the menu. Voice weights and character assets are not included.
