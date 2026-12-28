# Three Two Five

A three-player networked version of the Indian trick-taking card game **3-2-5** (Teen Do Paanch), built with Unity and [Mirror](https://github.com/MirrorNetworking/Mirror). One player hosts, two join, and the host runs the rules for everyone.

**Built with:** Unity 2020.3 LTS, C#, Mirror 57 (KCP transport), Unity UI

## The game

3-2-5 uses 30 cards: 8 to ace in every suit, plus the 7 of hearts and the 7 of spades.

1. Each player takes a seat with a target of **5**, **3** or **2** tricks.
2. Everyone is dealt five cards. The player with the target of 5 chooses the trump suit.
3. The remaining cards are dealt in batches of three and two, giving ten each.
4. Players must follow the suit that was led if they can. The highest trump wins the trick, or the highest card of the led suit if no trump was played. The winner leads next.
5. After ten tricks, anyone who beat their target is owed by those who fell short. That debt carries into the next game.

## How it works

- **Rules run on the host.** Clicking a card sends a Mirror `[Command]`. The host checks whose turn it is and whether the player followed suit, decides the trick, then broadcasts the move with a `[ClientRpc]`. Messages for one player, such as "your turn", use a `[TargetRpc]`.
- **One shuffle, shared by all.** The host shuffles a list of card indices and shares it through a `SyncList`. Every client deals from the same order, so no card objects are sent over the network.
- **Dealing is a coroutine.** It waits for three players, then seats, then the trump choice, before each stage of the deal.
- **Debt outlives the scene.** The scene reloads between games. A persistent storage object saves seats and debts by network connection, then restores them onto the new player objects.

### Code guide

The game code is in [`AR Card game/Assets/Scripts`](AR%20Card%20game/Assets/Scripts).

| Script | What it does |
|---|---|
| [`PlayerManager.cs`](AR%20Card%20game/Assets/Scripts/PlayerManager.cs) | Seats, dealing stages, trump, turn checks, trick winner and scoring. Start here. |
| [`Deck.cs`](AR%20Card%20game/Assets/Scripts/Deck.cs) | Shuffles, syncs the order and deals |
| [`Card.cs`](AR%20Card%20game/Assets/Scripts/Card.cs) | Suit, number and click handling for one card |
| [`PlayerSingleton.cs`](AR%20Card%20game/Assets/Scripts/PlayerSingleton.cs) | Shared state for the current game |
| [`IntermediateStorageManager.cs`](AR%20Card%20game/Assets/Scripts/IntermediateStorageManager.cs) | Carries seats and debts between games |
| [`DebtResolutionHandler.cs`](AR%20Card%20game/Assets/Scripts/DebtResolutionHandler.cs), [`CardExchangeHandler.cs`](AR%20Card%20game/Assets/Scripts/CardExchangeHandler.cs) | Settling debts by swapping cards (unfinished) |

## Run it

You need Unity **2020.3.15f2** and three copies of the game, which can all run on one PC.

1. Clone the repo and open the `AR Card game` folder in Unity.
2. In `Assets/Scripts/CardExchangeHandler.cs`, delete the unused line `using UnityEditor;`. It works in the editor but is not available in a player build.
3. Open `Assets/Scenes/SampleScene`, go to **File > Build Settings**, click **Add Open Scenes**, and build.
4. Start the game three times. Choose **Host (Server + Client)** in one and **Client** in the other two, leaving the address as `localhost`.
5. Pick a seat in each window. The player with the target of 5 clicks a card to set trump, and play begins.

## Status

This is a past project, shared as I left it. The first game, from choosing seats to the tenth trick, is implemented. These parts are not finished:

- **AR:** the original goal was to play on an augmented reality table, which is where the folder name comes from. No AR has been added yet.
- **Swapping cards to settle debts:** the code is drafted but commented out.
- **Later games in a session:** seats and debts carry over, but the 5, 3 and 2 targets are not applied again, so scores after the first game are unreliable.

## Credits and licence

The game code is under the [MIT License](LICENSE). Third-party assets keep their own licences:

- [Mirror](https://github.com/MirrorNetworking/Mirror): MIT, with bundled components listed in its [notice file](AR%20Card%20game/Assets/Mirror/Notice.txt)
- TextMesh Pro: Unity Technologies, under Unity's own terms; includes the Liberation Sans font (SIL Open Font License)
