# Siega – Pincer Movement (Multiplayer & Systems Architecture Showcase)

Selected core engineering modules from **Siega – Pincer Movement**, a 2D turn-based multiplayer mobile strategy game built from scratch in **Unity 6.0 (C#)** with **Unity Netcode for GameObjects** and a serverless **Firebase** backend.

> **Repository Note:** The full commercial Unity project is kept private ahead of Google Play and Apple App Store release. This repository contains decoupled architectural samples of the deterministic board rules engine, Alpha-Beta AI opponent, real-time multiplayer networking, social/live-ops services, and server-authoritative backend validation.

## System Architecture

```text
+-----------------------------------+     Unity Relay / Netcode      +-----------------------------------+
|         Unity Client (C#)         | <============================> |        Unity Host / Peer          |
| - Board & Pincer Rules Engine     |    Turn RPCs & State Sync      | - Authoritative Move Validation   |
| - Alpha-Beta Pruning AI Fallback  |                                +-----------------------------------+
| - Chat, Invites & RTL UI          |
+-----------------------------------+
                 |
                 | HTTPS / SDK (Auth, Social, Economy)
                 v
+------------------------------------------------------------------------+
|                            Firebase Backend                            |
| - Firebase Auth (Google, Apple, and Anonymous Sign-In + Linking)       |
| - Cloud Functions (TypeScript Server-Authoritative Currency & Rewards) |
| - Realtime Database (Leaderboards, Friends, & Granular Security Rules) |
+------------------------------------------------------------------------+