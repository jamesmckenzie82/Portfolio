using UnityEngine;

public class ParticleEmissionMultiplier {
	// https://discussions.unity.com/t/particlesystem-rateovertimemultiplier-and-rateoverdistancemultiplier-not-working-as-expected/658045/12

	private readonly ParticleSystem.MinMaxCurve initialRateOverTime;
	private readonly ParticleSystem.MinMaxCurve initialRateOverDistance;
	private ParticleSystem.EmissionModule emission;

	public ParticleEmissionMultiplier(ParticleSystem.EmissionModule emission) {
		this.initialRateOverDistance = emission.rateOverDistance;
		this.initialRateOverTime = emission.rateOverTime;
		this.emission = emission;
	}

	private static ParticleSystem.MinMaxCurve MultiplyConstant(ParticleSystem.MinMaxCurve minMaxCurve, float multiplier) {
		switch (minMaxCurve.mode) {
			case ParticleSystemCurveMode.Constant:
				return minMaxCurve.constant * multiplier;
			case ParticleSystemCurveMode.TwoConstants:
				return new ParticleSystem.MinMaxCurve(minMaxCurve.constantMin * multiplier, minMaxCurve.constantMax * multiplier);
			default:
				return minMaxCurve;
		}
	}

	public float RateOverTimeMultiplier {
		set {
			switch (this.initialRateOverTime.mode) {
				case ParticleSystemCurveMode.Curve:
				case ParticleSystemCurveMode.TwoCurves:
					this.emission.rateOverTimeMultiplier = value;
					break;
				default:
					this.emission.rateOverTime = MultiplyConstant(this.initialRateOverTime, value);
					break;
			}
		}
	}

	public float RateOverDistanceMultiplier {
		set {
			switch (this.initialRateOverDistance.mode) {
				case ParticleSystemCurveMode.Curve:
				case ParticleSystemCurveMode.TwoCurves:
					this.emission.rateOverDistanceMultiplier = value;
					break;
				default:
					this.emission.rateOverDistance = MultiplyConstant(this.initialRateOverDistance, value);
					break;
			}
		}
	}
}