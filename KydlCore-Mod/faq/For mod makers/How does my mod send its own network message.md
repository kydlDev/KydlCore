How does my mod send its own network message?

Use `KyRpc` (KydlCore 1.2.2 or newer). Register a handler once, for example in your plugin's Awake: `KyRpc.Register("MyMod_Hello", (sender, package) => { ... })`. The handler gets the sender's id and a `ZPackage` with the data. KydlCore adds the message to every world session for you, also to one that is already running, so you do not wait for the game's network to start.

Send with `KyRpc.ToServer(name, package)`, `KyRpc.ToEverybody(name, package)` or `KyRpc.ToPeer(peerId, name, package)`. `KyRpc.IsServer` tells you whether this game is the server (or a single-player game).

Names are global, so start them with your mod's name. A name can be registered once per session: a second registration of the same name is refused and logged. If your handler throws, KydlCore logs the message name and the sender and carries on. The mod must be installed on the server and on every player that sends or receives the message.
