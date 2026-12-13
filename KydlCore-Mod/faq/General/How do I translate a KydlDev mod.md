How do I translate a KydlDev mod?

Open BepInEx/config/<Mod>/translation/ (the mod writes English.json there at every start). Copy English.json, rename the copy to the game's language name (German.json, French.json ...) and translate the texts on the right; keep the keys on the left. Start the game and select that language: the texts are used at once. A text your file lacks stays English. Mods from before KydlCore 1.2.4 kept these files in BepInEx/config/<Mod>-translation/; the files are moved into the new folder once at the first start.
