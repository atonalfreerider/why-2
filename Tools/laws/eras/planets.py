"""A sun, planets, an Earth."""
from core import *


@law("kepler-newton")
def period(a, M):
    """Seconds for one round at distance a (m) round a mass M (kg)."""
    return 2 * pi * sqrt(a**3 / (G * M))


@check("kepler-newton")
def neptune():
    return period(30.07 * AU, Msun) / year


@curve("kepler-newton")
def rounds():
    return dict(x="distance from the Sun", xunit="AU", y="one round", yunit="years", logx=True, logy=True,
                line=[(r, period(r * AU, Msun) / year) for r in logspace(0.3, 40, 30)],
                points=[(0.387, 0.2408), (0.723, 0.6152), (1.0, 1.0), (1.524, 1.881), (5.204, 11.86), (9.58, 29.45), (19.2, 84.0), (30.07, 164.8)],
                source="NASA planetary fact sheet")
