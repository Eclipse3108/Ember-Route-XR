// Global, scene-independent game settings chosen from the menu.
// Static values persist across scene loads for the whole play session, so the
// menu can set the mode before loading the simulation scene.
public static class GameSettings
{
    // Guided mode shows every helper (wrist hints, the duck notification, the
    // fire aim target, the wrong-extinguisher warning and object highlights).
    // Self-guided mode shows none of them — the player figures it out alone.
    // Defaults to true so launching the sim directly (e.g. in the editor) is guided.
    public static bool ShowHints = true;

    // Fire-extinguisher practice mode. When true, the sim runs with no hints and
    // the virtual extinguisher is locked to the right controller so it lines up
    // with the real, sensor-equipped extinguisher the player is holding.
    // Realistic/Guided modes leave this false, so they behave exactly as before.
    public static bool ExtinguisherPractice = false;
}
