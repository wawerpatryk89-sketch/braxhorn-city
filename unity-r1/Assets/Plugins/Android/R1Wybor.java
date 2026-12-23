package com.braxhorn.r1;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import com.unity3d.player.UnityPlayer;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;

/** Systemowy wybór pliku z paczką miasta. Bez uprawnień do pamięci telefonu. */
public final class R1Wybor extends Fragment {
    public static volatile long skopiowane, calosc;
    private String odbiorca, folder;
    public static void otworz(final String odbiorca, final String folder) {
        final Activity a = UnityPlayer.currentActivity;
        a.runOnUiThread(() -> {
            if (a.getFragmentManager().findFragmentByTag("r1-wybor") != null) return;
            R1Wybor w = new R1Wybor(); Bundle b = new Bundle(); b.putString("o", odbiorca); b.putString("f", folder); w.setArguments(b);
            a.getFragmentManager().beginTransaction().add(w, "r1-wybor").commit();
        });
    }
    @Override public void onCreate(Bundle s) {
        super.onCreate(s); odbiorca = getArguments().getString("o"); folder = getArguments().getString("f");
        if (s != null) return;
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT); i.addCategory(Intent.CATEGORY_OPENABLE); i.setType("*/*"); i.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true);
        try { startActivityForResult(i, 77); } catch (Exception e) { koniec("BŁĄD:Nie można otworzyć wyboru pliku."); }
    }
    @Override public void onActivityResult(int r, int wynik, Intent d) {
        super.onActivityResult(r, wynik, d);
        if (r != 77) return;
        if (wynik != Activity.RESULT_OK || d == null) { koniec(""); return; }
        final java.util.ArrayList<Uri> l = new java.util.ArrayList<>();
        if (d.getClipData() != null) for (int i = 0; i < d.getClipData().getItemCount(); i++) l.add(d.getClipData().getItemAt(i).getUri()); else if (d.getData() != null) l.add(d.getData());
        final Activity a = getActivity();
        new Thread(() -> {
            String blad = null; int ok = 0;
            for (Uri u : l) {
                File t = null;
                try {
                    String n = "miasto.paczka"; long roz = 0;
                    try (Cursor c = a.getContentResolver().query(u, null, null, null, null)) { if (c != null && c.moveToFirst()) { int x = c.getColumnIndex(OpenableColumns.DISPLAY_NAME), y = c.getColumnIndex(OpenableColumns.SIZE); if (x >= 0 && c.getString(x) != null) n = c.getString(x); if (y >= 0) roz = c.getLong(y); } }
                    n = n.replaceAll("[^A-Za-z0-9._-]", "_"); int k = n.indexOf(".paczka"); n = (k > 0 ? n.substring(0, k) : n) + ".paczka";
                    calosc = roz; skopiowane = 0; new File(folder).mkdirs(); t = new File(folder, n + ".czesc");
                    if (roz > 0 && new File(folder).getUsableSpace() < roz + (100L << 20)) throw new java.io.IOException("Za mało miejsca w telefonie.");
                    try (InputStream we = a.getContentResolver().openInputStream(u); FileOutputStream wy = new FileOutputStream(t)) {
                        byte[] b = new byte[1 << 20]; int q; while ((q = we.read(b)) != -1) { wy.write(b, 0, q); skopiowane += q; } wy.getFD().sync();
                    }
                    if (!t.renameTo(new File(folder, n))) throw new java.io.IOException("Nie zapisano pliku.");
                    ok++;
                } catch (Exception e) { if (t != null) t.delete(); blad = e.getMessage(); }
            }
            final String w = blad != null ? "BŁĄD:" + blad : "OK:" + ok; a.runOnUiThread(() -> koniec(w));
        }, "R1Paczki").start();
    }
    private void koniec(String s) { calosc = 0; UnityPlayer.UnitySendMessage(odbiorca, "PoWyborze", s); if (isAdded()) getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss(); }
}
