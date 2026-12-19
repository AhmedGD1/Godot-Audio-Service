namespace AudioService;

/// <remarks>
/// <c>default(AudioOptions)</c> and <c>new AudioOptions()</c> zero-initialize and skip the optional
/// parameter values, so a <see cref="PitchScale"/> of 0 is treated as 1 by <c>PooledBusHandler</c>.
/// </remarks>
public readonly record struct AudioOptions(float VolumeDb = 0f, float PitchScale = 1f, float PitchVariance = 0f);