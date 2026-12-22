using System.Globalization;

// Cut once per lyric document. Live energy can colour the canvas, but can't
// change the cut list on a seek or turn an inferred accent into a word cue.
static class Director
{
    public static int[] Score(Verse[] lines,int tempo=0)
    {
        int[] cuts=new int[lines.Length];
        var motifs=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<lines.Length;i++)
        {
            var line=lines[i];
            string phrase=line.Text.Trim();
            if(phrase.Length==0){cuts[i]=9;continue;}
            if(motifs.TryGetValue(phrase,out int first)){cuts[i]=first;continue;}
            double held=i+1<lines.Length?lines[i+1].At-line.At:4;
            double rest=i>0?line.At-lines[i-1].At:0;
            int n=StringInfo.ParseCombiningCharacters(phrase).Length;
            bool accent=phrase[^1] is '!' or '！' or '?' or '؟' or '।';
            bool quick=line.Words.Length>=3 && line.Words[^1].At-line.Words[0].At<1.9;
            bool breath=phrase.IndexOfAny([',','،','—',';','…'])>=0;
            bool driving=tempo>=128 && held<3.8 && n>=12;
            int style=held<.85 ? 9 : accent ? 0 : quick || driving || n/held>11 ? 2 :
                rest>=7 || held>6 ? 9 : breath ? 7 : n<11 || tempo is >0 and <=72 ? 9 : n>=28 ? 0 :
                i>0 && cuts[i-1]==4 ? 10 : 4;
            motifs.Add(phrase,style);cuts[i]=style;
        }
        return cuts;
    }
}
