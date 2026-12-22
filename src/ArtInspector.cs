public partial class Player
{
    Image cropPreview;
    TextBlock cropNote;
    string presentationReason="";
    internal static Int32Rect Crop(int width,int height,double aspect,double x,double y)
    {
        int cw=Math.Clamp((int)Math.Round(height*aspect),1,width);
        int ch=Math.Clamp((int)Math.Round(width/aspect),1,height);
        return new((int)Math.Round((width-cw)*x),(int)Math.Round((height-ch)*y),cw,ch);
    }
    BitmapSource cropSource, cropResult;
    Int32Rect cropBounds;
    BitmapSource CropImage(double aspect)
    {
        if(activeArt==null||fromNetwork){cropSource=cropResult=null;return null;}
        var rect=Crop(activeArt.PixelWidth,activeArt.PixelHeight,aspect,p.FocusX,p.FocusY);
        if(cropSource!=activeArt||cropBounds!=rect){
            cropSource=activeArt;cropBounds=rect;
            cropResult=new CroppedBitmap(activeArt,rect);cropResult.Freeze();
        }
        return cropResult;
    }
    string ArtInfo()
    {
        if(activeArt==null)return "No artwork available";
        var source=Media.SourceSize(activeArt);
        return $"{provenance}\nOriginal {source.Width} × {source.Height}    /    Decoded {activeArt.PixelWidth} × {activeArt.PixelHeight}\n{presentationReason}";
    }
    void InspectArt(double width,double height,bool full,bool motion)
    {
        var source=activeArt;
        bool eligible=source!=null&&!fromNetwork;
        bool enough=eligible&&FillAllowed(2,source.PixelWidth,source.PixelHeight,width,height,false);
        bool match=enough&&FillAllowed(0,source.PixelWidth,source.PixelHeight,width,height,false);
        string current=full?"Full bleed":motion?"Living Canvas":"Framed";
        string detail=!eligible?"Protected framing":!enough?"Too few pixels for this display":!match?"Wide crop would lose detail":"Fits this display";
        presentationReason=$"{current} · {detail}   /   Auto selects {(match?"Fill":"Living Cinema")}";
        if(cropSource!=source||fromNetwork)cropResult=cropSource=null;
        var preview=full||cropPreview!=null?CropImage(width/height):null;
        cinema.Source=full?preview:null;
        if(cropPreview!=null){
            cropPreview.Source=preview;
            cropNote.Text=eligible?"CROP STUDY":"CROP UNAVAILABLE";
        }
        if(artStatus!=null)artStatus.Text=ArtInfo();
    }
}
