# Night Shift | Pier 09

A single-player Unity prototype about life on the docks and technical rooftop fights. Work shifts, make friends and furnish your apartment, or head straight into sparring and paid bouts.

## Play in Unity

1. Clone the repository and add its root folder in Unity Hub.
2. Open with Unity 6000.6.5f1 and allow the URP and Input System packages to resolve.
3. Open **Assets/NightShift/Pier09.unity**, press Play and focus the Game tab. The environment is built at runtime.

Create a resident to enter Block C. Use WASD to walk, E to interact or click a picture to queue an activity. Choose Pier 09 to visit the gym and canteen. The phone offers home upgrades, club activities and training.

Auto cycles through Idle, Care and Off. Idle animates free time. Care can use time to meet low needs and stops before a rent payment. Move to interrupt an automatic task. Stop clears the queue.

## Combat

T opens the free frame lab. F starts a paid bout. A and D move, W and S control lateral movement, J K U I attack, Space guards and O uses a class move. In the lab use Tab to change targets, M for moves, P to pause and N to step a tick. Esc returns home.

## Development

Use **Pier 09 > Run duel tests** for the baseline duel and life tests. The additional rooftop tests are in Assets/NightShift/Editor. The Windows build menu targets Pier09. A standalone build has not been verified.

Progress is local to PlayerPrefs. No personal save, Unity Library cache or local editor bridge is required.
