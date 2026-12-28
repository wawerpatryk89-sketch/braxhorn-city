// Funkcja dla narzędzia wykonującego JS w sesji Codex z Sound.
// Jedno wywołanie rezerwuje co najwyżej jeden nowy WAV. Zwrócony wynik jest prywatny.
(async function braxhornSound(tools, root, opts = {}) {
  const group = opts.group || "teksty";
  const runtime = opts.windows ? "py -3" : "python3";
  if (!["teksty","probki","przyklady"].includes(group)) throw Error("Zły zestaw");
  if (opts.job != null && !/^[a-f0-9]{64}$/.test(opts.job)) throw Error("Zły identyfikator");
  const run = async (op) => {
    const res = await tools.exec_command({
      cmd: runtime + (group === "teksty" ? " partie.py " + op : " glosy.py " + op + " --zestaw " + group),
      workdir: root, max_output_tokens: 50000, yield_time_ms: 30000
    });
    if (res.exit_code !== 0) throw Error("Sprawdź kolejkę. Wysłanie wstrzymane.");
    return JSON.parse(res.output);
  };
  const plan = await run(opts.dryRun === true ? "plan" : ("nastepne" + (opts.job ? " " + opts.job : "")));
  const todo = plan.wiersze.find(j => j.status === "nagrywaj" && (!opts.job || j.job === opts.job));
  if (!todo || opts.dryRun === true) return {plan};
  if (typeof tools.mcp__codex_apps__sound_extend_audio !== "function") throw Error("W tej sesji brak Sound.");
  if (!/^[a-f0-9]{64}$/.test(todo.job)) throw Error("Błąd odczytu planu");
  const data = await run("zlecenie " + todo.job);
  if (data.status === "pomin") return {plan};
  const x = data.sound;
  if (data.job !== todo.job || !x || !/^voice_[A-Za-z0-9_-]+$/.test(x.voice_id) ||
      x.caption.language !== "Polish" || x.transcript_mode !== "transcript" ||
      !x.transcript.length || !(x.seconds > 0 && x.seconds <= 30) ||
      new Set(x.transcript.map(t => t.text)).size !== x.transcript.length ||
      x.transcript.some((t,i) => !(t.start >= (i ? x.transcript[i-1].end : 0) && t.start < t.end && t.end <= x.seconds)) ||
      x.source_state || x.retry_task_id) throw Error("Sprawdź ręcznie zarezerwowaną kwestię.");
  // Nie powtarzaj po zerwaniu połączenia. Pozostaw blokadę do sprawdzenia historii.
  const result = await tools.mcp__codex_apps__sound_extend_audio(x);
  return {job:data.job, filenames:data.pliki || [data.plik], seconds:x.seconds, result};
})
