using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// NetworkTransform variant where the owning client is authoritative over its own position.
/// Add this instead of NetworkTransform to the Player prefab.
/// </summary>
[DisallowMultipleComponent]
public class ClientNetworkTransform : NetworkTransform
{
    /// <summary>Returning false makes the owning client write position instead of the server.</summary>
    protected override bool OnIsServerAuthoritative() => false;
}
