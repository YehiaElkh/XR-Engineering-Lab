// ============================================================
// SystemTypes.cs : types partagés par tous les scripts
// ============================================================

/// <summary>Les 5 états possibles du robot.</summary>
public enum SystemState
{
    Idle,       // en attente (au démarrage)
    Running,    // en marche
    Stopped,    // arrêté par l'opérateur
    Emergency,  // arrêt d'urgence
    Locked      // verrouillé par la sécurité (collision / alerte)
}

/// <summary>Les commandes qu'un opérateur (bouton ou voix) peut envoyer.</summary>
public enum CommandType
{
    Start,      // Démarrer
    Stop,       // Arrêter
    Emergency,  // Urgence
    Reset       // Réinitialiser (déverrouiller)
}

/// <summary>Résultat du contrôle de cohérence commande / retour d'état.</summary>
public enum CoherenceStatus
{
    Coherent,   // état confirmé = état attendu
    Pending,    // des messages sont encore "en vol" (latence)
    Mismatch    // commande refusée ou écart entre robot et retour d'état
}
