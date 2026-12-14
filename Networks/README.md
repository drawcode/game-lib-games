# Networks

Wrappers for platform services. The service code sits behind defines, so a game turns on only the
services it ships with.

| File | Service | Defines |
|---|---|---|
| `GameNetworks.cs` | Leaderboards and achievements (Game Center, Google Play) | `GAMENETWORK_USE_UNITY`, `GAMENETWORK_*` |
| `GameNetworkUnity.cs` | Unity's social platform API | none (always compiled) |
| `SocialNetworks.cs` | Facebook and Twitter sharing and sign-in | `SOCIAL_USE_*` |
| `AnalyticsNetworks.cs` | Analytics events | `ANALYTICS_UNITY`, `ANALYTICS_GAMEANALYTICS` |
| `CloudNetworks.cs` | Cloud saves | `CLOUD_SYNCHRONO` |
| `BroadcastNetworks.cs` | Gameplay recording (the service has closed) | `BROADCAST_USE_EVERYPLAY` |
| `ProductNetworks.cs`, `ProductNetworkUnity.cs` | In-app purchases | `PURCHASE_USE_UNITY`, `PURCHASE_USE_*` |

App ids and keys are read at run time from the game's own config (`AppConfigs`), never from this repo.
Ads moved out of this lib to a separate ads and purchases lib.
