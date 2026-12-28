using static SpaceMercs.Delegates;

namespace SpaceMercs {
    static class Encounter {

        // Check if we get intercepted when journeying
        public static void CheckForInterception(AstronomicalObject aoFrom, AstronomicalObject aoTo, double dJourneyTime, Team PlayerTeam, double dFract, ShowMessageDelegate showMessage, ShowMessageDecisionDelegate showConfirmation, Action<Mission?> runMission) {
            if (dJourneyTime < Const.SecondsPerDay / 2.0) {
                runMission(null); // Very fast drive in system, or very short hop
                return;
            }
            if (Const.DEBUG_ENCOUNTER_FREQ_MOD <= 0.0) {
                runMission(null);
                return;
            }

            // Calculate interception chance
            double dDanger = Const.BaseInterceptionChance;
            int iFromSize = (aoFrom is HabitableAO haof) ? haof.BaseSize : 0;
            int iToSize = (aoTo is HabitableAO haot) ? haot.BaseSize : 0;

            // Travelling between two locations in the same system
            if (aoFrom.GetSystem() == aoTo.GetSystem()) {
                if (iFromSize + iToSize > 6) {
                    runMission(null); // No chance of pirates when travelling between bases in a system if they're both big or one is very big, as these routes are well policed.
                    return;
                }
                // One or the other is a colony, so it's safer
                dDanger -= (double)(iFromSize + iToSize);
                // Check if we're travelling from a planet to one of its satellites, or vice versa, and double the safety bonus
                if (aoFrom is Planet && aoTo is Moon mnt && mnt.Parent == aoFrom) dDanger -= (double)(iFromSize + iToSize);
                else if (aoFrom is Moon mnf && aoTo is Planet && mnf.Parent == aoTo) dDanger -= (double)(iFromSize + iToSize);
            }
            // Interstellar routes are much emptier
            else {
                dDanger -= Const.InterstellarTravelSafetyBonus;
            }

            // Greater risk if you're not very friendly with the target system
            if (PlayerTeam.GetRelations(aoFrom) < 2) dDanger -= (PlayerTeam.GetRelations(aoFrom) - 2) * 2.0;
            if (PlayerTeam.GetRelations(aoTo) < 2) dDanger -= (PlayerTeam.GetRelations(aoTo) - 2) * 2.0;

            // Take into account journey time (if short). We should really look at distance here, but if we're travelling fast then it's harder to attack us, too.
            double dDays = dJourneyTime / Const.SecondsPerDay;
            if (dDays < 5.0) dDanger -= (5.0 - dDays) * 2.0;

            // Did we get intercepted?
            Random rand = new Random();
            double dIntercept = rand.NextDouble() * Const.BaseEncounterScarcity / Math.Max(0.0001, Const.DEBUG_ENCOUNTER_FREQ_MOD);

            // If not intercepted then return
            if (dIntercept > dDanger) {
                runMission(null);
                return;
            }

            // Work out which species we're dealing with
            Race? rc = null; // Unknown alien race

            // Work out which race this is, biased by how far through the journey you are
            if (rand.NextDouble() < dFract) rc = aoTo.GetSystem().GetRandomRace(rand);
            else rc = aoFrom.GetSystem().GetRandomRace(rand);
            if (rc is null && aoFrom.GetSystem().Owner is not null) rc = aoFrom.GetSystem().Owner;
            if (rc is null && aoTo.GetSystem().Owner is not null) rc = aoTo.GetSystem().Owner;

            // No luck with system owners so test sector owners
            if (rc is null) {
                if (aoFrom.GetSystem().Sector.Inhabitant == null) rc = aoTo.GetSystem().Sector.Inhabitant;
                else if (aoTo.GetSystem().Sector.Inhabitant == null) rc = aoFrom.GetSystem().Sector.Inhabitant;
                else if (rand.NextDouble() > 0.5) rc = aoFrom.GetSystem().Sector.Inhabitant;
                else rc = aoTo.GetSystem().Sector.Inhabitant;
            }

            // Still not found a suitable owning race?
            if (rc is null) {
                runMission(null);
                return;
            }

            // Increase chance of aggressive/passive encounter based on race
            dIntercept -= rc.Aggression;

            // Drive concealment makes it significantly less likely that your ship will be attacked
            if (PlayerTeam.PlayerShip.IsConcealed) dIntercept += 3d;

            // Calculate the difficulty of this mission, based on the distance from home
            int iDiff = (int)((aoFrom.GetRandomMissionDifficulty(rand) * (1.0 - dFract)) + (aoTo.GetRandomMissionDifficulty(rand) * dFract));
            ShipEngine minDrive = StaticData.GetMinimumDriveByDistance(AstronomicalObject.CalculateDistance(aoFrom, aoTo)) ?? throw new Exception("Mission not reachable!");

            // Was this a hostile interception or a passive one?
            if (dIntercept > dDanger - (Const.DEBUG_ALL_ENCOUNTERS_INACTIVE ? 100000d : 15d)) {
                InactiveEncounter(rc, dDanger - dIntercept, rand, iDiff, PlayerTeam, minDrive, showMessage, showConfirmation, runMission);
            }
            else {
                ActiveEncounter(rc, iDiff, PlayerTeam, minDrive, showMessage, showConfirmation, runMission, false);
            }
        }

        // Do an inactive encounter
        private static void InactiveEncounter(Race rc, double dDanger, Random rand, int iDiff, Team PlayerTeam, ShipEngine minDrive, ShowMessageDelegate showMessage, ShowMessageDecisionDelegate showConfirmation, Action<Mission?> runMission) {
            string strDesc = rc.Known ? rc.Name : "unidentified alien";
            string strMessage = $"You have detected a distress signal from a nearby {strDesc} vessel.\nDo you want to investigate?";
            showConfirmation(strMessage, () => ResolveInactiveEncounter(rc, dDanger, rand, iDiff, PlayerTeam, minDrive, showMessage, showConfirmation, runMission), () => runMission(null));
        }
        private static void ResolveInactiveEncounter(Race rc, double dDanger, Random rand, int iDiff, Team PlayerTeam, ShipEngine minDrive, ShowMessageDelegate showMessage, ShowMessageDecisionDelegate showConfirmation, Action<Mission?> runMission) {
            // If race != null then it could turn out to be trap (->Active)
            if (rand.NextDouble() * 50.0 < dDanger && !Const.DEBUG_ALL_ENCOUNTERS_INACTIVE) {
                ActiveEncounter(rc, iDiff, PlayerTeam, minDrive, showMessage, showConfirmation, runMission, true);
                return;
            }

            // Scan for life forms. If none then can just collect resources.
            string strDesc = rc.Known ? rc.Name : "unidentified alien";
            bool bLifeForms = (rand.NextDouble() > 0.3);

            // No life forms - let's just get salvage
            if (!bLifeForms) {
                double dTime = Math.Round(2.0 + rand.NextDouble() * iDiff, 2);
                string strMessageSalvage = $"You have discovered a stranded {strDesc} freighter.\nNo life forms have been detected.\nDo you want to salvage usable items (" + dTime + " days)?";
                Mission missSalvage = Mission.CreateSalvageMission(rc, iDiff, (float)(dTime * Const.SecondsPerDay));
                showConfirmation(strMessageSalvage, () => runMission(missSalvage), () => runMission(null));
                return;
            }

            // OK, so there are life forms...
            // Ship might be friendly - they could offer cash to help them with repairs (which takes time)
            bool bFriendly = (rand.NextDouble() * 20.0 > dDanger);
            if (bFriendly) {
                double dTime = Math.Round(2.0 + rand.NextDouble() * iDiff, 2);
                double dReward = Math.Round((dTime * 5.0) + (rand.NextDouble() * (iDiff + 2.0) / 2.0), 2);
                string strMessageRepairs = $"You have discovered a stranded {strDesc} freighter.\nThey request your help for repairs.\nTime = {dTime} days; Reward = {dReward} credits.\nWill you help?";
                Mission missRepair = Mission.CreateRepairMission(rc, (float)(dTime * Const.SecondsPerDay), dReward); ;
                showConfirmation(strMessageRepairs, () => runMission(missRepair), () => runMission(null));
                return;
            }
        
            // Otherwise you will need a hostile boarding party
            string strMessageBoarding = $"You have discovered a stranded {strDesc} vessel.\nScans have detected hostile life forms.\nDo you wish to board?";
            Mission missBoard = Mission.CreateBoardingPartyMission(rc, iDiff);
            showConfirmation(strMessageBoarding, () => runMission(missBoard), () => runMission(null));
        }
        
        // Do an active encounter
        private static void ActiveEncounter(Race rc, int iDiff, Team PlayerTeam, ShipEngine minDrive, ShowMessageDelegate showMessage, ShowMessageDecisionDelegate showConfirmation, Action<Mission?> runMission, bool ambush) {
            // Generate a mission, including the random ship
            Mission miss = Mission.CreateShipCombatMission(rc, iDiff, minDrive);
            string strRace = rc.Known ? rc.Name : "unidentified alien";

            // If this ship is clearly underclassed then try again with a higher diff
            // Aggressive races are more likely to want a fight
            double pVal = PlayerTeam.PlayerShip.EstimatedStrength;
            int rel = PlayerTeam.GetRelations(rc);
            double aggressionMod = (10.0 + rc.Aggression - rel) / 10.0; // Higher for more aggressive races -> estimate of own strength is higher. If good relations then lower.
            if (miss.ShipTarget!.EstimatedStrength * Const.ShipRelativeStrengthScale * aggressionMod < pVal) {
                miss = Mission.CreateShipCombatMission(rc, iDiff + 1, minDrive);
                // If the ship is still underclassed then give up - the player ship is tough enough to be safe in this system
                if (miss.ShipTarget!.EstimatedStrength * Const.ShipRelativeStrengthScale * aggressionMod < pVal) {
                    string strPassive = $"You find a harmless {strRace} vessel which flies off as soon as you arrive.";
                    if (ambush) showMessage(strPassive, () => runMission(null));
                    else runMission(null);
                    return;
                }
            }

            // Can attempt to flee (if faster accel) or fight. If slower/equal speed then must fight.
            string strMessage = $"You have been ambushed by a hostile {strRace} vessel.";
            if (PlayerTeam.PlayerShip.CanOutrun(miss.ShipTarget)) {
                string strFlee = strMessage + "\nYou can outrun the ambushers. Do you want to flee?";
                showConfirmation(strFlee, () => runMission(null), () => runMission(miss));
            }
            else {
                string strFight = strMessage + "\nPrepare to fight!";
                showMessage(strFight, () => runMission(miss));
            }
        }
    }
}
