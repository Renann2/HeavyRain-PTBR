// Tradução PT-BR do Heavy Rain (fã) - motor do instalador.
// Lê os arquivos originais do jogo, troca só os textos e grava os recursos alterados no FIM dos
// arquivos .dat/.dNN, apontando o índice (.idx/.idm/.dbg) para eles. Nada original é sobrescrito.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

public static class HRPatch
{
    public static Action<string> Log = delegate(string s) { Console.WriteLine(s); };

    static uint BE32(byte[] b, int p) { return (uint)(b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]); }
    static ushort BE16(byte[] b, int p) { return (ushort)(b[p] << 8 | b[p + 1]); }
    static void PutBE32(byte[] b, int p, uint v) { b[p] = (byte)(v >> 24); b[p + 1] = (byte)(v >> 16); b[p + 2] = (byte)(v >> 8); b[p + 3] = (byte)v; }
    static void PutBE16(byte[] b, int p, int v) { b[p] = (byte)(v >> 8); b[p + 1] = (byte)v; }

    public static string Sha1(byte[] b) { using (var s = SHA1.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", ""); }
    public static string Sha1File(string f) { return Sha1(File.ReadAllBytes(f)); }

    static string DataFile(string dir, string bas, uint fi) { return Path.Combine(dir, bas + (fi == 0 ? ".dat" : ".d" + fi.ToString("00"))); }

    class Edit { public int Off; public byte[] Data; }
    class Res { public int Arch; public uint Cls, Id, OrigSize, FullSize; public string Sha; public List<Edit> Edits = new List<Edit>(); }
    class Arch { public string Name, Dir, IdxSha, IdmSha, DbgSha; }

    static byte[] Inflate(byte[] src, int off, int len)
    {
        using (var ms = new MemoryStream(src, off, len))
        using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
        using (var o = new MemoryStream()) { ds.CopyTo(o); return o.ToArray(); }
    }
    static byte[] Deflate(byte[] src, int off, int len)
    {
        using (var o = new MemoryStream())
        {
            using (var ds = new DeflateStream(o, CompressionLevel.Optimal, true)) ds.Write(src, off, len);
            return o.ToArray();
        }
    }

    // segs: 'segs' ver(2) n(2) full(4) zsize(4); n * [czs(2) cs(2) off(4)] ; corpo alinhado a 16
    static byte[] Unsegs(byte[] b, List<byte[]> chunksRaw, List<bool> chunkComp)
    {
        int n = BE16(b, 6); uint full = BE32(b, 8);
        int bas = (16 + 8 * n + 15) & ~15;
        var outp = new MemoryStream();
        for (int i = 0; i < n; i++)
        {
            int czs = BE16(b, 16 + 8 * i), cs = BE16(b, 18 + 8 * i); uint off = BE32(b, 20 + 8 * i);
            if (cs == 0) cs = 65536; if (czs == 0) czs = 65536;
            int st = bas + (int)(off & ~1u);
            bool comp = (off & 1) != 0 && czs != cs;
            byte[] raw = new byte[czs]; Buffer.BlockCopy(b, st, raw, 0, czs);
            chunksRaw.Add(raw); chunkComp.Add(comp);
            byte[] d = comp ? Inflate(b, st, czs) : raw;
            if (d.Length != cs) throw new Exception("bloco com tamanho inesperado");
            outp.Write(d, 0, d.Length);
        }
        if (outp.Length != full) throw new Exception("recurso com tamanho inesperado");
        return outp.ToArray();
    }

    static byte[] Resegs(byte[] orig, byte[] data, List<byte[]> chunksRaw, List<bool> chunkComp, bool[] dirty)
    {
        int n = BE16(orig, 6);
        int bas = (16 + 8 * n + 15) & ~15;
        byte[] hdr = new byte[bas]; Buffer.BlockCopy(orig, 0, hdr, 0, bas);
        var body = new MemoryStream();
        for (int i = 0; i < n; i++)
        {
            int cst = i * 65536, cl = Math.Min(65536, data.Length - cst);
            byte[] cz; bool comp;
            if (!dirty[i]) { cz = chunksRaw[i]; comp = chunkComp[i]; }
            else
            {
                cz = Deflate(data, cst, cl); comp = true;
                if (cz.Length >= cl) { cz = new byte[cl]; Buffer.BlockCopy(data, cst, cz, 0, cl); comp = false; }
            }
            while (body.Length % 16 != 0) body.WriteByte(0);
            long a0 = bas + body.Length;
            if (a0 / 1048576 != (a0 + cz.Length - 1) / 1048576)
            {
                long pad = (a0 / 1048576 + 1) * 1048576 - a0;
                body.Write(new byte[pad], 0, (int)pad);
            }
            uint off = (uint)body.Length;
            PutBE16(hdr, 16 + 8 * i, cz.Length & 0xffff);
            PutBE16(hdr, 18 + 8 * i, cl & 0xffff);
            PutBE32(hdr, 20 + 8 * i, off | (comp ? 1u : 0u));
            body.Write(cz, 0, cz.Length);
        }
        PutBE32(hdr, 8, (uint)data.Length); PutBE32(hdr, 12, (uint)body.Length);
        byte[] r = new byte[bas + body.Length];
        Buffer.BlockCopy(hdr, 0, r, 0, bas); body.Position = 0; body.Read(r, bas, (int)body.Length);
        return r;
    }

    static List<Arch> archs; static List<Res> resl;

    static void ReadPatch(string patchFile)
    {
        byte[] p;
        using (var fs = File.OpenRead(patchFile))
        using (var gz = new GZipStream(fs, CompressionMode.Decompress))
        using (var ms = new MemoryStream()) { gz.CopyTo(ms); p = ms.ToArray(); }
        if (Encoding.ASCII.GetString(p, 0, 8) != "HRPTBR01") throw new Exception("Arquivo de patch inválido.");
        int pos = 8;
        Func<string> str = delegate() { int l = (int)BE32(p, pos); pos += 4; string s = Encoding.UTF8.GetString(p, pos, l); pos += l; return s; };
        archs = new List<Arch>();
        int na = (int)BE32(p, pos); pos += 4;
        for (int i = 0; i < na; i++) { var ar = new Arch { Name = str(), Dir = str(), IdxSha = str(), IdmSha = str(), DbgSha = str() }; ar.Dir = ar.Dir.Replace('\\', Path.DirectorySeparatorChar); archs.Add(ar); }
        resl = new List<Res>();
        int nr = (int)BE32(p, pos); pos += 4;
        for (int i = 0; i < nr; i++)
        {
            var r = new Res();
            r.Arch = (int)BE32(p, pos); r.Cls = BE32(p, pos + 4); r.Id = BE32(p, pos + 8); r.OrigSize = BE32(p, pos + 12); r.FullSize = BE32(p, pos + 16); pos += 20;
            r.Sha = str();
            int ne = (int)BE32(p, pos); pos += 4;
            for (int j = 0; j < ne; j++)
            {
                var e = new Edit(); e.Off = (int)BE32(p, pos); int l = (int)BE32(p, pos + 4); pos += 8;
                e.Data = new byte[l]; Buffer.BlockCopy(p, pos, e.Data, 0, l); pos += l; r.Edits.Add(e);
            }
            resl.Add(r);
        }
    }

    // 0 = original, 1 = já traduzido, -1 = desconhecido
    public static int Estado(string jogo, string patchFile, string bak)
    {
        ReadPatch(patchFile);
        bool orig = true;
        foreach (var a in archs)
        {
            string d = Path.Combine(jogo, a.Dir);
            if (!File.Exists(Path.Combine(d, a.Name + ".idx"))) return -2;
            if (Sha1File(Path.Combine(d, a.Name + ".idx")) != a.IdxSha) orig = false;
        }
        if (orig) return 0;
        return File.Exists(Path.Combine(bak, "tamanhos.txt")) ? 1 : -1;
    }

    public static void Instalar(string jogo, string patchFile, string bak)
    {
        ReadPatch(patchFile);
        Directory.CreateDirectory(bak);
        var tam = new List<string>();
        for (int ai = 0; ai < archs.Count; ai++)
        {
            var a = archs[ai]; string d = Path.Combine(jogo, a.Dir);
            foreach (var ext in new[] { "idx", "idm", "dbg" })
            {
                string f = Path.Combine(d, a.Name + "." + ext);
                string want = ext == "idx" ? a.IdxSha : ext == "idm" ? a.IdmSha : a.DbgSha;
                if (Sha1File(f) != want) throw new Exception("O arquivo " + a.Name + "." + ext + " não é o original. Verifique a integridade dos arquivos na Steam e rode de novo.");
                File.Copy(f, Path.Combine(bak, a.Name + "." + ext), true);
            }
            foreach (var f in Directory.GetFiles(d, a.Name + ".d*"))
            {
                string ext = Path.GetExtension(f);
                if (ext == ".dat" || (ext.Length == 4 && ext.StartsWith(".d") && char.IsDigit(ext[2]) && char.IsDigit(ext[3])))
                    tam.Add(a.Dir.Replace(Path.DirectorySeparatorChar, '\\') + "|" + Path.GetFileName(f) + "|" + new FileInfo(f).Length);
            }
        }
        File.WriteAllLines(Path.Combine(bak, "tamanhos.txt"), tam.ToArray());

        int feitos = 0;
        for (int ai = 0; ai < archs.Count; ai++)
        {
            var a = archs[ai]; string d = Path.Combine(jogo, a.Dir);
            byte[] idx = File.ReadAllBytes(Path.Combine(d, a.Name + ".idx"));
            byte[] idm = File.ReadAllBytes(Path.Combine(d, a.Name + ".idm"));
            byte[] dbg = File.ReadAllBytes(Path.Combine(d, a.Name + ".dbg"));
            int nidx = (int)BE32(idx, 0x64);
            var pos = new Dictionary<ulong, int>();
            for (int i = 0; i < nidx; i++) { int q = 0x68 + 28 * i; pos[((ulong)BE32(idx, q) << 32) | BE32(idx, q + 8)] = q; }
            // localiza (offset, tamanho) de cada recurso alterado dentro do .idm e do .dbg
            var alvos = new HashSet<ulong>();
            foreach (var r in resl)
            {
                if (r.Arch != ai) continue;
                int qq;
                if (pos.TryGetValue(((ulong)r.Cls << 32) | r.Id, out qq)) alvos.Add(((ulong)BE32(idx, qq + 12) << 32) | BE32(idx, qq + 16));
            }
            var mIdm = new KeyValuePair<byte[], Dictionary<ulong, List<int>>>(idm, Achar(idm, alvos));
            var mDbg = new KeyValuePair<byte[], Dictionary<ulong, List<int>>>(dbg, Achar(dbg, alvos));
            var abertos = new Dictionary<uint, FileStream>();
            try
            {
                foreach (var r in resl)
                {
                    if (r.Arch != ai) continue;
                    int q;
                    if (!pos.TryGetValue(((ulong)r.Cls << 32) | r.Id, out q)) throw new Exception("Recurso não encontrado no índice.");
                    uint off = BE32(idx, q + 12), sz = BE32(idx, q + 16), fi = BE32(idx, q + 24);
                    if (sz != r.OrigSize) throw new Exception("Recurso com tamanho diferente do esperado (versão do jogo diferente?).");
                    FileStream fs;
                    if (!abertos.TryGetValue(fi, out fs)) { fs = new FileStream(DataFile(d, a.Name, fi), FileMode.Open, FileAccess.ReadWrite); abertos[fi] = fs; }
                    byte[] orig = new byte[sz]; fs.Position = off; int lido = 0;
                    while (lido < sz) { int k = fs.Read(orig, lido, (int)sz - lido); if (k <= 0) throw new Exception("Leitura incompleta."); lido += k; }
                    if (Sha1(orig) != r.Sha) throw new Exception("Um recurso do jogo não é o original. Verifique a integridade dos arquivos na Steam e rode de novo.");
                    byte[] novo;
                    bool segs = sz >= 16 && orig[0] == 's' && orig[1] == 'e' && orig[2] == 'g' && orig[3] == 's';
                    if (segs)
                    {
                        var raw = new List<byte[]>(); var comp = new List<bool>();
                        byte[] data = Unsegs(orig, raw, comp);
                        if (data.Length != r.FullSize) throw new Exception("Tamanho descompactado inesperado.");
                        bool[] dirty = new bool[raw.Count];
                        foreach (var e in r.Edits)
                        {
                            Buffer.BlockCopy(e.Data, 0, data, e.Off, e.Data.Length);
                            for (int c = e.Off / 65536; c <= (e.Off + e.Data.Length - 1) / 65536; c++) dirty[c] = true;
                        }
                        novo = Resegs(orig, data, raw, comp, dirty);
                    }
                    else
                    {
                        novo = (byte[])orig.Clone();
                        foreach (var e in r.Edits) Buffer.BlockCopy(e.Data, 0, novo, e.Off, e.Data.Length);
                    }
                    long fim = fs.Length; long noff = (fim + 2047) & ~2047L;
                    if (noff + novo.Length > 0xFFFFFFFFL) throw new Exception("Arquivo de dados grande demais.");
                    fs.Position = fim; if (noff > fim) fs.Write(new byte[noff - fim], 0, (int)(noff - fim));
                    fs.Write(novo, 0, novo.Length);
                    PutBE32(idx, q + 12, (uint)noff); PutBE32(idx, q + 16, (uint)novo.Length);
                    ulong chave = ((ulong)off << 32) | sz;
                    foreach (var mp in new[] { mIdm, mDbg })
                    {
                        List<int> hits;
                        if (!mp.Value.TryGetValue(chave, out hits) || hits.Count != 1) throw new Exception("Índice auxiliar inesperado.");
                        PutBE32(mp.Key, hits[0], (uint)noff); PutBE32(mp.Key, hits[0] + 4, (uint)novo.Length);
                    }
                    feitos++;
                    if (feitos % 50 == 0) Log("  " + feitos + " de " + resl.Count + " recursos...");
                }
            }
            finally { foreach (var fs in abertos.Values) fs.Dispose(); }
            File.WriteAllBytes(Path.Combine(d, a.Name + ".idm"), idm);
            File.WriteAllBytes(Path.Combine(d, a.Name + ".dbg"), dbg);
            File.WriteAllBytes(Path.Combine(d, a.Name + ".idx"), idx);
        }
    }

    static Dictionary<ulong, List<int>> Achar(byte[] buf, HashSet<ulong> alvos)
    {
        var d = new Dictionary<ulong, List<int>>();
        for (int j = 0; j + 8 <= buf.Length; j++)
        {
            ulong k = ((ulong)BE32(buf, j) << 32) | BE32(buf, j + 4);
            if (!alvos.Contains(k)) continue;
            List<int> l; if (!d.TryGetValue(k, out l)) { l = new List<int>(); d[k] = l; }
            l.Add(j);
        }
        return d;
    }

    public static void Desinstalar(string jogo, string bak)
    {
        foreach (var l in File.ReadAllLines(Path.Combine(bak, "tamanhos.txt")))
        {
            var c = l.Split('|'); string f = Path.Combine(Path.Combine(jogo, c[0].Replace('\\', Path.DirectorySeparatorChar)), c[1]); long t = long.Parse(c[2]);
            if (File.Exists(f) && new FileInfo(f).Length > t) using (var fs = new FileStream(f, FileMode.Open, FileAccess.Write)) fs.SetLength(t);
        }
    }
}
