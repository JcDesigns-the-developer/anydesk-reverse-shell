r.Add("put", (c, a) =>
        {
            string[] p = a.Split(' ', 2);
            if (p.Length < 2 || !long.TryParse(p[0], out long size))
            {
                c.Err("usage: put <bytes> <path>");
                return;
            }

            string path = c.Resolve(p[1]);
            c.Term.BeginSink(new FileSink(path, size));
            c.Ok($"READY {size} -> {path}");
        });