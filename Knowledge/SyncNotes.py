"""在临时副本校验后合并角色渲染笔记。默认只预演，传 --apply 才会修改指定库。"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile
from datetime import datetime

HERE = Path(__file__).resolve().parent
UNITY = Path("Notion/Unity Shader")
TOPIC = "梨诺角色渲染"
CASES = UNITY / "05-案例/综合案例" / TOPIC
PLAN = json.loads((HERE / "Changes.json").read_text(encoding="utf-8-sig"))


def prepare(vault, stage):
    """只在库副本修改。按原文哈希和唯一文本定位，保留编码、换行及原有内容。"""
    for file in list(vault.glob("*.md")) + list((vault / UNITY).rglob("*.md")):
        copy = stage / file.relative_to(vault)
        copy.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(file, copy)
    # 已按原版导入过的库只同步本次修改过的案例文件。其他章节、MOC 和 AGENTS 保持原样。
    if (vault / CASES).is_dir():
        # 版本指纹来自工程历史稿，不把用户库中的未知改动列为可替换版本。
        revisions = [
            json.loads((HERE / name).read_text(encoding="utf-8-sig"))
            for name in PLAN["caseBaselines"]
        ]
        before = {}
        for title in PLAN["notes"]:
            if Path(title).name != title:
                raise ValueError(f"不合法的标题 {title}")
            path = CASES / f"{title}.md"
            known = {rev[path.as_posix()] for rev in revisions}
            incoming = (HERE / TOPIC / path.name).read_bytes()
            if known == {hashlib.sha256(incoming).hexdigest()}:
                continue
            target = stage / path
            if not target.is_file():
                raise ValueError(f"库中缺少 {path}，停止同步。")
            current = target.read_bytes()
            if current == incoming:
                continue
            if hashlib.sha256(current).hexdigest() not in known:
                raise ValueError(f"{path} 在导入后有过修改，保留原文，请手工核对。")
            before[path] = current
            target.write_bytes(incoming)
        return before

    if len(list((stage / UNITY).rglob("*.md"))) != PLAN["count"]:
        raise ValueError("笔记数量有变或已合并，未修改原库。")
    before = {}
    for item in PLAN["changes"]:
        path = Path(item["path"])
        if path.is_absolute() or ".." in path.parts or not (
            path == Path("AGENTS.md") or path.is_relative_to(UNITY)
        ):
            raise ValueError(path)
        data = (stage / path).read_bytes()
        if hashlib.sha256(data).hexdigest() != item["sha256"]:
            raise ValueError(f"{path} 版本已变，停止合并。")
        before[path] = data
        text = data.decode("utf-8")
        newline = "\r\n" if "\r\n" in text else "\n"
        for start, end in item["edits"]:
            if text.count(start) != 1:
                raise ValueError(f"{path} 锚点不唯一，未合并。{start}")
            text = text.replace(start, end.replace("\n", newline))
        (stage / path).write_bytes(text.encode("utf-8"))
    existing = {p.stem for p in vault.rglob("*.md")}
    for title in PLAN["notes"]:
        if Path(title).name != title or title in existing:
            raise FileExistsError(f"库中已有同名笔记或文件名不合法 {title}")
        path = CASES / f"{title}.md"
        before[path] = None
        (stage / path).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(HERE / TOPIC / path.name, stage / path)
    return before


def check(root, vault):
    shell = shutil.which("pwsh") or shutil.which("powershell")
    if not shell:
        raise RuntimeError("需要 PowerShell 执行附录 B 校验。")
    subprocess.run([shell, "-NoProfile", "-File", str(HERE / "CheckNotes.ps1"),
                    "-Vault", str(root), "-Attachments", str(vault / "attachments")], check=True)


def replace_file(path, data):
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as tmp:
        tmp.write(data)
    try:
        os.replace(tmp.name, path)
    finally:
        Path(tmp.name).unlink(missing_ok=True)


def apply_changes(vault, stage, before):
    stamp = datetime.now().strftime("%Y%m%d_%H%M%S_%f")
    backup = vault.parent / f"{vault.name}_LiNuo_{stamp}.zip"
    with zipfile.ZipFile(backup, "x", compression=zipfile.ZIP_DEFLATED) as archive:
        for path, data in before.items():
            if data is not None:
                archive.writestr(path.as_posix(), data)
    print("原文件已备份到", backup, flush=True)
    written = {}
    try:
        for path, previous in before.items():
            out = vault / path
            if not out.resolve().is_relative_to(vault):
                raise ValueError(f"目标路径超出库范围 {out}")
            current = out.read_bytes() if out.exists() else None
            if current != previous:
                raise RuntimeError(f"校验后文件发生变化 {out}")
            out.parent.mkdir(parents=True, exist_ok=True)
            data = (stage / path).read_bytes()
            if previous is None:
                with out.open("xb") as file:
                    file.write(data)
            else:
                replace_file(out, data)
            written[out] = data
        check(vault, vault)
    except BaseException:
        # 仅回滚本次写入，跳过运行期间发生的其他修改。
        for out, data in reversed(written.items()):
            if out.exists() and out.read_bytes() == data:
                old = before[out.relative_to(vault)]
                if old is None:
                    out.unlink()
                else:
                    replace_file(out, old)
        raise


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--vault", type=Path, default=Path(r"E:\Data\ObsidianData\ObsidianData"))
    parser.add_argument("--apply", action="store_true")
    options = parser.parse_args()
    destination = options.vault.resolve(strict=True)
    with tempfile.TemporaryDirectory(prefix="LiNuoNotes_") as temp:
        staging = Path(temp)
        originals = prepare(destination, staging)
        check(staging, destination)
        added = sum(data is None for data in originals.values())
        print(f"已校验副本，新增 {added} 篇，更新 {len(originals) - added} 个文件。", flush=True)
        if not originals:
            print("笔记已是当前版本。未改动原库。")
        elif options.apply:
            apply_changes(destination, staging, originals)
            print("已合并至", destination / CASES)
        else:
            print("预演完成。原库保持不变。")