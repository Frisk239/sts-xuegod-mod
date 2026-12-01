# Adopt Pressure Overdraft as XueGod's Core Mechanic

Status: accepted

We will build XueGod around a single original core mechanic — **Pressure Overdraft** (borrowing future turn resources now and managing the resulting stackable **Pressure** burden) — branching into three archetypes (**All-Nighter Burst**, **Under-Pressure Scaling**, and **Blame-Shift Control**), rather than cloning Watcher's three-stance loop or carrying forward the prototype's ad-hoc `Graft` attack-redirection hack.

## Considered Options

- **Watcher-style three-stance cycle (Involution / Slacking / Epiphany)**: Mechanically proven in `WatcherMod`, but directly overlaps with Watcher's design space rather than carving out a distinct niche.
- **Exam Prompt / Bell Counter mechanics**: Fresh high-school themes, but require heavier custom HUD tracking and less naturally unify the existing classmate jokes (`压力着你`, `内卷`, `都怪钿哥`, `那咋啦`).
- **Pressure Overdraft (mirror opposite of Regent's Stars)**: Completely unoccupied across all 6 vanilla STS2 characters + `WatcherMod` (Regent banks resources ahead of time; XueGod borrows against future turns), naturally powers three distinct archetypes, and removes the fragile `AttackCommand` reflection hack from `Graft`.

## Consequences

- Every card, relic, and potion in XueGod's pool should relate cleanly to Pressure generation, Under-Pressure scaling, Blame-Shift conversion, or high-school utility support.
- Overdraft is explicit on specific cards (plus rare relic/power exceptions) rather than allowing arbitrary 0-energy casting of neutral/colorless cards, keeping balance controllable.
- **Pressure Cap & Meltdown**: Default cap is `6`; next-turn energy drain deducts `min(energy, pressure)` and carries over any unpaid stacks. Hitting the cap triggers **破防 (Meltdown)** for the turn (blocking further overdraft gains, applying `1` Vulnerable, and adding a `1`-cost Retain/Exhaust **走神 (Daydream)** card that causes `3` HP loss at turn end if left in hand). This creates real tension near the cap and prevents trivial zero-setup overdraft infinites while still rewarding earned, Watcher-like slim-deck combo loops built from disciplined draw, energy, and Blame-Shift clearing.
- The signature rare power **学神形态 (XueGod Form)** directly anchors the Pressure system (granting Pressure each turn while neutralizing Pressure's energy drain) instead of generating unrelated token cards.
- The prototype's `Graft` mechanic is dropped permanently.
- All Pressure hooks must remain multiplayer-deterministic and strictly scoped to `Owner.Player`.
