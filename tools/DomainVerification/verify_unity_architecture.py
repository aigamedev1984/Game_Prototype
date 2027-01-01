#!/usr/bin/env python3
"""Static architecture guardrails for the Unity runtime source tree."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
UNITY_PROJECT_ROOT = REPO_ROOT / "UnityProject"
ASSETS_ROOT = UNITY_PROJECT_ROOT / "Assets"
PROJECT_ASSETS_ROOT = ASSETS_ROOT / "_Project"
RUNTIME_ROOT = PROJECT_ASSETS_ROOT / "Runtime"
EDITOR_ROOT = PROJECT_ASSETS_ROOT / "Editor"
TEST_ROOT = PROJECT_ASSETS_ROOT / "Tests"
REQUIRED_ADAPTER_ASSEMBLIES = {
    "STL.Adapters.Unity.Core",
    "STL.Adapters.Unity.World",
    "STL.Adapters.Unity.Player",
    "STL.Adapters.Unity.Inventory",
    "STL.Adapters.Unity.Harvesting",
    "STL.Adapters.Unity.Time",
    "STL.Adapters.Unity.Survival",
    "STL.Adapters.Unity.Building",
    "STL.Adapters.Unity.Construction",
}
REQUIRED_DOMAIN_ASSEMBLIES = {
    "STL.Core.Contracts",
    "STL.Gameplay.Survival",
    "STL.Gameplay.Inventory",
    "STL.Gameplay.Harvesting",
    "STL.Gameplay.Construction",
    "STL.Gameplay.TimeWeather",
    "STL.Gameplay.Interaction",
    "STL.Persistence.Contracts",
    "STL.Gameplay.Player",
    "STL.World.Procedural",
}
FORBIDDEN_NETWORK_PATTERNS = (
    re.compile(r"\bUnityWebRequest\b"),
    re.compile(r"\bHttpClient\b"),
    re.compile(r"\bWebClient\b"),
    re.compile(r"\bTcpClient\b"),
    re.compile(r"\bUdpClient\b"),
    re.compile(r"\bWebSocket\b"),
    re.compile(r"\bSystem\.Net\.Http\b"),
    re.compile(r"\bUnityEngine\.Networking\b"),
    re.compile(r"\bWWW\s*\("),
)


def fail(message: str) -> None:
    print(f"FAIL: {message}", file=sys.stderr)


def main() -> int:
    errors: list[str] = []
    asmdef_paths = sorted(RUNTIME_ROOT.rglob("*.asmdef"))
    if not asmdef_paths:
        fail("No runtime assembly definitions were found.")
        return 1

    assemblies: dict[str, dict] = {}
    paths_by_name: dict[str, Path] = {}
    for path in asmdef_paths:
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            errors.append(f"Invalid assembly definition {path.relative_to(REPO_ROOT)}: {exc}")
            continue
        name = data.get("name")
        if not isinstance(name, str) or not name:
            errors.append(f"Assembly definition has no valid name: {path.relative_to(REPO_ROOT)}")
            continue
        if name in assemblies:
            errors.append(f"Duplicate assembly name: {name}")
            continue
        assemblies[name] = data
        paths_by_name[name] = path

    for name in sorted(REQUIRED_DOMAIN_ASSEMBLIES):
        if name not in assemblies:
            errors.append(f"Required domain assembly is missing: {name}")
        elif assemblies[name].get("noEngineReferences") is not True:
            errors.append(f"Domain assembly must set noEngineReferences=true: {name}")

    for name in sorted(REQUIRED_ADAPTER_ASSEMBLIES):
        if name not in assemblies:
            errors.append(f"Required capability adapter assembly is missing: {name}")
        elif assemblies[name].get("noEngineReferences") is not False:
            errors.append(f"Unity adapter assembly must allow engine references: {name}")

    graph: dict[str, list[str]] = {name: [] for name in assemblies}
    for name, data in assemblies.items():
        references = data.get("references", [])
        if not isinstance(references, list):
            errors.append(f"Assembly references must be an array: {name}")
            continue
        for reference in references:
            if reference in assemblies:
                graph[name].append(reference)
            elif not isinstance(reference, str) or not reference:
                errors.append(f"Invalid assembly reference in {name}: {reference!r}")
            elif reference.startswith("STL."):
                errors.append(f"Unresolved internal STL assembly reference in {name}: {reference}")

    visiting: set[str] = set()
    visited: set[str] = set()

    def visit(name: str) -> None:
        if name in visiting:
            errors.append(f"Assembly dependency cycle detected at: {name}")
            return
        if name in visited:
            return
        visiting.add(name)
        for dependency in graph.get(name, []):
            visit(dependency)
        visiting.remove(name)
        visited.add(name)

    for name in graph:
        visit(name)

    for name in REQUIRED_DOMAIN_ASSEMBLIES:
        if name in graph and any(reference.startswith("STL.Adapters.Unity.") for reference in graph[name]):
            errors.append(f"Domain assembly must not depend on Unity adapters: {name}")

    for name, path in paths_by_name.items():
        if assemblies[name].get("noEngineReferences") is not True:
            continue
        for source in path.parent.rglob("*.cs"):
            text = source.read_text(encoding="utf-8")
            if re.search(r"\busing\s+UnityEngine\b|\bUnityEngine\s*\.", text):
                errors.append(
                    f"UnityEngine reference found inside engine-independent assembly {name}: "
                    f"{source.relative_to(REPO_ROOT)}"
                )

    player_adapter_root = RUNTIME_ROOT / "Adapters" / "Unity" / "Player"
    for source in sorted(player_adapter_root.glob("*.cs")):
        if source.name == "PlayerInputAdapter.cs":
            continue
        source_text = source.read_text(encoding="utf-8")
        if re.search(r"new\s+InputAction\s*\(", source_text):
            errors.append(
                f"Player input actions must be owned by PlayerInputAdapter: {source.relative_to(REPO_ROOT)}"
            )

    for source in sorted(RUNTIME_ROOT.rglob("*.cs")):
        text = source.read_text(encoding="utf-8")
        for pattern in FORBIDDEN_NETWORK_PATTERNS:
            if pattern.search(text):
                errors.append(
                    f"Runtime network API {pattern.pattern!r} found in {source.relative_to(REPO_ROOT)}"
                )

    # Editor tooling and test assemblies must remain isolated from player runtime code.
    editor_asmdef = EDITOR_ROOT / "STL.Editor.asmdef"
    if not editor_asmdef.is_file():
        errors.append("Editor-only scene bootstrap assembly is missing.")
    else:
        try:
            editor_data = json.loads(editor_asmdef.read_text(encoding="utf-8"))
            if editor_data.get("includePlatforms") != ["Editor"]:
                errors.append("STL.Editor must be restricted to the Editor platform.")
            for reference in editor_data.get("references", []):
                if isinstance(reference, str) and reference.startswith("STL.") and reference not in assemblies:
                    errors.append(f"Editor assembly has unresolved internal reference: {reference}")
        except (OSError, json.JSONDecodeError) as exc:
            errors.append(f"Invalid Editor assembly definition: {exc}")

    editmode_asmdef = TEST_ROOT / "EditMode" / "STL.Tests.EditMode.asmdef"
    if not editmode_asmdef.is_file():
        errors.append("EditMode test assembly definition is missing.")
    else:
        try:
            editmode_data = json.loads(editmode_asmdef.read_text(encoding="utf-8"))
            if editmode_data.get("includePlatforms") != ["Editor"]:
                errors.append("EditMode tests must be restricted to the Editor platform.")
            for reference in editmode_data.get("references", []):
                if isinstance(reference, str) and reference.startswith("STL.") and reference not in assemblies:
                    errors.append(f"EditMode test assembly has unresolved internal reference: {reference}")
            if "TestAssemblies" not in editmode_data.get("optionalUnityReferences", []):
                errors.append("EditMode test assembly must reference Unity TestAssemblies.")
        except (OSError, json.JSONDecodeError) as exc:
            errors.append(f"Invalid EditMode test assembly definition: {exc}")

    playmode_asmdef = TEST_ROOT / "PlayMode" / "STL.Tests.PlayMode.asmdef"
    if not playmode_asmdef.is_file():
        errors.append("PlayMode test assembly definition is missing.")
    else:
        try:
            playmode_data = json.loads(playmode_asmdef.read_text(encoding="utf-8"))
            for reference in playmode_data.get("references", []):
                if isinstance(reference, str) and reference.startswith("STL.") and reference not in assemblies:
                    errors.append(f"PlayMode test assembly has unresolved internal reference: {reference}")
            if "TestAssemblies" not in playmode_data.get("optionalUnityReferences", []):
                errors.append("PlayMode test assembly must reference Unity TestAssemblies.")
        except (OSError, json.JSONDecodeError) as exc:
            errors.append(f"Invalid PlayMode test assembly definition: {exc}")

    editor_settings = UNITY_PROJECT_ROOT / "ProjectSettings" / "EditorSettings.asset"
    version_control_settings = UNITY_PROJECT_ROOT / "ProjectSettings" / "VersionControlSettings.asset"
    if not editor_settings.is_file() or "m_SerializationMode: 2" not in editor_settings.read_text(encoding="utf-8"):
        errors.append("Unity asset serialization must be configured as Force Text.")
    if not version_control_settings.is_file() or "m_Mode: Visible Meta Files" not in version_control_settings.read_text(encoding="utf-8"):
        errors.append("Unity version control mode must be Visible Meta Files.")

    # Every asset and folder under Assets must have a committed, unique Unity GUID.
    seen_guids: dict[str, Path] = {}
    if ASSETS_ROOT.is_dir():
        for asset in sorted(ASSETS_ROOT.rglob("*")):
            if asset.name.endswith(".meta"):
                continue
            meta = Path(str(asset) + ".meta")
            if not meta.is_file():
                errors.append(f"Unity asset/folder is missing its committed .meta file: {asset.relative_to(REPO_ROOT)}")
                continue
            match = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$", meta.read_text(encoding="utf-8"), re.MULTILINE)
            if not match:
                errors.append(f"Unity metadata has no valid 32-character GUID: {meta.relative_to(REPO_ROOT)}")
                continue
            guid = match.group(1).lower()
            if guid in seen_guids:
                errors.append(
                    f"Duplicate Unity GUID {guid}: {seen_guids[guid].relative_to(REPO_ROOT)} and "
                    f"{meta.relative_to(REPO_ROOT)}"
                )
            else:
                seen_guids[guid] = meta

    if errors:
        for error in errors:
            fail(error)
        return 1

    print(
        f"PASS: {len(assemblies)} runtime assemblies; "
        f"acyclic dependencies; domain assemblies are Unity-independent; "
        f"no runtime network APIs detected."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
