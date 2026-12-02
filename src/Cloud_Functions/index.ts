
export const ProcessReferralReward = functions.https.onCall(async (data, context) => {
    // Authenticate Request
    if (!context.auth) {
        throw new functions.https.HttpsError("unauthenticated", "User must be logged in.");
    }

    const inviterUid = data.inviterUid;
    const inviteeUid = context.auth.uid; // Secured via context

    if (inviterUid === inviteeUid) {
        throw new functions.https.HttpsError("invalid-argument", "Self-referrals are not allowed.");
    }

    const db = admin.database();
    const referralCheckRef = db.ref(`players/${inviteeUid}/referral/referredBy`);

    // Prevent Multiple Claims per Account
    const checkSnapshot = await referralCheckRef.once("value");
    if (checkSnapshot.exists()) {
        throw new functions.https.HttpsError("already-exists", "Referral reward already claimed for this account.");
    }

    const REWARD_COINS = 500;

    // Multi-Path Atomic Execution
    const updates = {
        [`players/${inviteeUid}/referral/referredBy`]: inviterUid,

        // Auto-add mutual friendship
        [`players/${inviterUid}/friends/${inviteeUid}`]: true,
        [`players/${inviteeUid}/friends/${inviterUid}`]: true,

        // Record inviter's referral log
        [`players/${inviterUid}/referral/invitees/${inviteeUid}`]: Date.now()
    }

    await db.ref().update(updates);

    // Safely Increment Coin Balance on Server
    await db.ref(`players/${inviterUid}/pInfo/eu`).transaction(c => (c || 0) + REWARD_COINS);
    await db.ref(`players/${inviteeUid}/pInfo/eu`).transaction(c => (c || 0) + REWARD_COINS);

    return { status: "success", rewardAmount: REWARD_COINS };
});

export const CheckCost = functions.https.onCall(async (data, context) => {
    if (!context.auth) {
        throw new functions.https.HttpsError("unauthenticated", "User must be logged in.");
    }
    const uId = context.auth.uid;
    const nxn = data.nxn;
    const stage = data.stage;

    const ref = admin.database().ref("players").child(uId).child("pInfo").child(stage % 2 == 0 ? "eu" : "cns");
    const playerCurrencyValue = await ref.get()
    const cost = await admin.database().ref("online").child(nxn).child((stage % 2 == 0 ? stage / 2 : stage / 2 + 1).toString()).child("cost").get()

    if(playerCurrencyValue.val() > cost.val())
        return { success: true}
    else
        return { success: false}
})

export const OnMatchEnded = functions.database.ref('online/matches/{matchId}/winnerId').onCreate(async (snap, context) =>
{
    // Check winReason and Evaluate State 
    // Give Prizes and XPoints
    try
    {
        const nxnSnap = await snap.ref.parent?.child("nxn").get();
        const nxn = nxnSnap?.val();
        
        const winReasonSnap = await snap.ref.parent?.child("winReason").get();
        const winReason = winReasonSnap?.val();

        const pIdSnap = await snap.ref.parent?.child("pId").get();
        const pId = pIdSnap?.val();
        const opIdSnap = await snap.ref.parent?.child("opId").get();
        const opId = opIdSnap?.val();
        const pStageSnap = await snap.ref.parent?.child("pStage").get();
        const pStage = (pStageSnap?.val() / 2).toString();
        const opStageSnap = await snap.ref.parent?.child("pStage").get();
        const opStage = (opStageSnap?.val() / 2).toString();
        
        switch (winReason) {
            case "NormalWin":
            case "OpponentSurrendered":
                if (pId == snap.val()) {
                    // Player with pId is The Winner
                    const prizeSnap = await admin.database().ref("online").child(nxn).child(pStage).child("prize").get();
                    const prize = prizeSnap.val();
                    const costTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                    const costType = costTypeSnap.val();
                    const xpSnap = await admin.database().ref("online").child("XP").child(nxn).child(pStage).child("win").get();
                    const xp = xpSnap.val();
                    switch (costType) {
                        case "c":
                            InEnUnits(pId, prize);
                            break;
                        case "e":
                            InCoins(pId, prize);
                            InTotWinningCoins(pId, prize);
                            InWeeklyWinnings(pId, prize);
                            break;
                    }
                    InTotWinningMatches(pId);
                    InTotMatches(pId);
                    InXP(pId, xp);
                    const opXPSnap = await admin.database().ref("online").child("XP").child(nxn).child(opStage).child("lose").get();
                    const opXP = opXPSnap.val();
                    InTotMatches(opId);
                    InXP(opId, opXP);
                }
                else {
                    const prizeSnap = await admin.database().ref("online").child(nxn).child(opStage).child("prize").get();
                    const prize = prizeSnap.val();
                    const costTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                    const costType = costTypeSnap.val();
                    const xpSnap = await admin.database().ref("online").child("XP").child(nxn).child(opStage).child("win").get();
                    const xp = xpSnap.val();
                    switch (costType) {
                        case "c":
                            InEnUnits(opId, prize);
                            break;
                        case "e":
                            InCoins(opId, prize);
                            InTotWinningCoins(opId, prize);
                            InWeeklyWinnings(opId, prize);
                            break;
                    }
                    InTotWinningMatches(opId);
                    InTotMatches(opId);
                    InXP(opId, xp);
                    const pXPSnap = await admin.database().ref("online").child("XP").child(nxn).child(pStage).child("lose").get();
                    const pXP = pXPSnap.val();
                    InTotMatches(pId);
                    InXP(pId, pXP);
                }
                break;
            case "ClientTimeoutForfiet":
                // The Player With pId is The Winner
                const prizeSnap = await admin.database().ref("online").child(nxn).child(pStage).child("prize").get();
                const prize = prizeSnap.val();
                const costTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                const costType = costTypeSnap.val();
                const xpSnap = await admin.database().ref("online").child("XP").child(nxn).child(pStage).child("win").get();
                const xp = xpSnap.val();
                switch (costType) {
                    case "c":
                        InEnUnits(pId, prize);
                        break;
                    case "e":
                        InCoins(pId, prize);
                        InTotWinningCoins(pId, prize);
                        InWeeklyWinnings(pId, prize);
                        break;
                }
                InTotWinningMatches(pId);
                InTotMatches(pId);
                InXP(pId, xp);
                const opXPSnap = await admin.database().ref("online").child("XP").child(nxn).child(opStage).child("lose").get();
                const opXP = opXPSnap.val();
                InTotMatches(opId);
                InXP(opId, opXP);
                break;
            case "HostDisconnected":
                const stateSnap = await snap.ref.parent?.child("state").get();
                const state = stateSnap?.val();
                const turnCountSnap = await snap.ref.parent?.child("TurnCount").get();
                const turnCount = turnCountSnap?.val();

                if (state == "Finished") return;
                else if (state == "Dist" || turnCount < 2) {
                    // Draw
                    // Return to The Player Match Cost
                    const pCostSnap = await admin.database().ref("online").child(nxn).child(pStage).child("cost").get();
                    const pCost = pCostSnap.val();
                    const pCostTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                    const pCostType = pCostTypeSnap.val();
                    switch (pCostType) {
                        case "c":
                            InCoins(pId, pCost);
                            break;
                        case "e":
                            InEnUnits(pId, pCost);
                            break;
                    }
                    // Return to The Opponent Match Cost
                    const opCostSnap = await admin.database().ref("online").child(nxn).child(opStage).child("cost").get();
                    const opCost = opCostSnap.val();
                    const opCostTypeSnap = await admin.database().ref("players").child(opId).child('pInfo').child('cOe').get();
                    const opCostType = opCostTypeSnap.val();
                    switch (opCostType) {
                        case "c":
                            InCoins(opId, opCost);
                            break;
                        case "e":
                            InEnUnits(opId, opCost);
                            break;
                    }
                }
                else if (state == "Play") {
                    // Evaluate State
                    const hPieceCountSnap = await snap.ref.parent?.child("hPieceCount").get();
                    const hPieceCount = hPieceCountSnap?.val();
                    const cPieceCountSnap = await snap.ref.parent?.child("cPieceCount").get();
                    const cPieceCount = cPieceCountSnap?.val();
                    let pieceCount = 12;
                    if (nxn == "5x5")
                        pieceCount = 12;
                    else if (nxn == "7x7")
                        pieceCount = 24;
                    else if (nxn == "9x9")
                        pieceCount = 40;
                    if (hPieceCount <= 0.2 * pieceCount && cPieceCount >= 0.5 * pieceCount) {
                        // Player with opId Wins
                        const prizeSnap = await admin.database().ref("online").child(nxn).child(opStage).child("prize").get();
                        const prize = prizeSnap.val();
                        const costTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                        const costType = costTypeSnap.val();
                        const xpSnap = await admin.database().ref("online").child("XP").child(nxn).child(opStage).child("win").get();
                        const xp = xpSnap.val();
                        switch (costType) {
                            case "c":
                                InEnUnits(opId, prize);
                                break;
                            case "e":
                                InCoins(opId, prize);
                                InTotWinningCoins(opId, prize);
                                InWeeklyWinnings(opId, prize);
                                break;
                        }
                        InTotWinningMatches(opId);
                        InTotMatches(opId);
                        InXP(opId, xp);
                        InTotMatches(pId);
                    }
                    else {
                        // Draw
                        // Return to The Player Match Cost
                        const pCostSnap = await admin.database().ref("online").child(nxn).child(pStage).child("cost").get();
                        const pCost = pCostSnap.val();
                        const pCostTypeSnap = await admin.database().ref("players").child(pId).child('pInfo').child('cOe').get();
                        const pCostType = pCostTypeSnap.val();
                        switch (pCostType) {
                            case "c":
                                InCoins(pId, pCost);
                                break;
                            case "e":
                                InEnUnits(pId, pCost);
                                break;
                        }
                        // Return to The Opponent Match Cost
                        const opCostSnap = await admin.database().ref("online").child(nxn).child(opStage).child("cost").get();
                        const opCost = opCostSnap.val();
                        const opCostTypeSnap = await admin.database().ref("players").child(opId).child('pInfo').child('cOe').get();
                        const opCostType = opCostTypeSnap.val();
                        switch (opCostType) {
                            case "c":
                                InCoins(opId, opCost);
                                break;
                            case "e":
                                InEnUnits(opId, opCost);
                                break;
                        }
                    }
                }
                break;
        }
    }
    catch{
        console.log("Error Ending Match")
    }
    
    // Remove Match Branch
    snap.ref.parent?.remove();
});