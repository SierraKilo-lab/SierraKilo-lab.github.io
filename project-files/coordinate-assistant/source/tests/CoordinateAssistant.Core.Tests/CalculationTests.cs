using CoordinateAssistant.Core;
using Xunit;
using A = CoordinateAssistant.Core.AnchorPosition;
using S = CoordinateAssistant.Core.CoordinateSystem;

namespace CoordinateAssistant.Core.Tests;
public class CalculationTests
{
    private static PointCalculationRequest Request(decimal x = 0, decimal y = 0, decimal w = 200, decimal h = 400, A input = A.TopLeft, A target = A.Center, S system = S.Screen, decimal ox = 0, decimal oy = 0) => new(new(new(x, y), new(w, h)), input, target, system, new(ox, oy));
    [Theory]
    [InlineData(0,0,200,400,A.TopLeft,A.Center,S.Screen,100,200)]
    [InlineData(0,0,200,400,A.TopLeft,A.BottomRight,S.Screen,200,400)]
    [InlineData(100,200,200,400,A.Center,A.TopLeft,S.Screen,0,0)]
    [InlineData(100,200,200,400,A.Center,A.BottomRight,S.Screen,200,400)]
    [InlineData(-50,-100,200,400,A.TopLeft,A.Center,S.Screen,50,100)]
    [InlineData(1,2,2,4,A.TopLeft,A.Center,S.Screen,2,4)]
    [InlineData(0,0,1,1,A.TopLeft,A.Center,S.Screen,0.5,0.5)]
    [InlineData(100,200,200,400,A.BottomRight,A.TopLeft,S.Screen,-100,-200)]
    [InlineData(0,0,200,400,A.BottomLeft,A.Center,S.Cartesian,100,200)]
    [InlineData(0,0,200,400,A.TopLeft,A.Center,S.Cartesian,100,-200)]
    [InlineData(0,0,200,400,A.BottomLeft,A.TopRight,S.Cartesian,200,400)]
    [InlineData(100,200,200,400,A.Center,A.TopLeft,S.Cartesian,0,400)]
    public void KnownPoints(double x,double y,double w,double h,A input,A target,S system,double expectedX,double expectedY)
        => Assert.Equal(new((decimal)expectedX,(decimal)expectedY), Calculator.Calculate(Request((decimal)x,(decimal)y,(decimal)w,(decimal)h,input,target,system)).TargetPoint);
    [Fact] public void FractionalT006() => Assert.Equal(new(.2m,.4m), Calculator.Calculate(Request(.1m,.2m,.2m,.4m)).TargetPoint);
    [Theory]
    [InlineData(A.Center,100,100,A.Center,A.TopLeft,50,150)]
    [InlineData(A.Center,100,100,A.Center,A.Center,100,200)]
    [InlineData(A.MiddleRight,100,100,A.MiddleLeft,A.TopLeft,200,150)]
    [InlineData(A.MiddleLeft,100,100,A.MiddleRight,A.TopLeft,-100,150)]
    [InlineData(A.BottomCenter,100,100,A.TopCenter,A.TopLeft,50,400)]
    [InlineData(A.TopCenter,100,100,A.BottomCenter,A.TopLeft,50,-100)]
    [InlineData(A.Center,400,600,A.Center,A.TopLeft,-100,-100)]
    [InlineData(A.BottomRight,100,100,A.BottomRight,A.TopLeft,100,300)]
    [InlineData(A.Center,100,100,A.Center,A.BottomRight,150,250)]
    [InlineData(A.TopRight,100,100,A.TopLeft,A.TopLeft,200,0)]
    public void KnownPlacements(A target,int w,int h,A alignment,A output,int x,int y)
        => Assert.Equal(new(x,y), Calculator.Calculate(new PlacementCalculationRequest(Request(target:target),new(w,h),alignment,output)).ResultPoint);
    [Theory]
    [InlineData(A.BottomLeft,150)] [InlineData(A.TopLeft,250)]
    public void CartesianPlacement(A output,int y) => Assert.Equal(new(50,y), Calculator.Calculate(new PlacementCalculationRequest(Request(input:A.BottomLeft,system:S.Cartesian),new(100,100),A.Center,output)).ResultPoint);
    [Fact] public void Offsets()
    {
        var request = Request(ox:10,oy:-20);
        Assert.Equal(new(110,180), Calculator.Calculate(request).TargetPoint);
        Assert.Equal(new(60,130), Calculator.Calculate(new PlacementCalculationRequest(request,new(100,100),A.Center,A.TopLeft)).ResultPoint);
    }
    // Independent absolute geometry fixtures: anchors indexed in row order on known rectangles.
    private static readonly Point2D[] ReferenceScreen = [new(10,20),new(110,20),new(210,20),new(10,220),new(110,220),new(210,220),new(10,420),new(110,420),new(210,420)];
    private static readonly Point2D[] PlacementLocal = [new(0,0),new(50,0),new(100,0),new(0,50),new(50,50),new(100,50),new(0,100),new(50,100),new(100,100)];
    public static IEnumerable<object[]> PointCombinations() { foreach(var system in Enum.GetValues<S>()) foreach(var a in Enum.GetValues<A>()) foreach(var b in Enum.GetValues<A>()) yield return [system,a,b]; }
    public static IEnumerable<object[]> PlacementCombinations() { foreach(var p in PointCombinations()) foreach(var c in Enum.GetValues<A>()) foreach(var d in Enum.GetValues<A>()) yield return [p[0],p[1],p[2],c,d]; }
    private static Point2D Absolute(A anchor,S system) { var p=ReferenceScreen[(int)anchor]; return system==S.Screen?p:new(p.X,-p.Y); }
    [Theory, MemberData(nameof(PointCombinations))]
    public void All162PointCombinations(S system,A a,A b)
    {
        var start=Absolute(a,system); var request=Request(start.X,start.Y,input:a,target:b,system:system);
        Assert.Equal(Absolute(b,system),Calculator.Calculate(request).TargetPoint);
    }
    [Theory, MemberData(nameof(PlacementCombinations))]
    public void All13122PlacementCombinations(S system,A a,A b,A c,A d)
    {
        var start=Absolute(a,system); var target=Absolute(b,system);
        var result=Calculator.Calculate(new PlacementCalculationRequest(Request(start.X,start.Y,input:a,target:b,system:system),new(100,100),c,d));
        var localC=PlacementLocal[(int)c]; var localD=PlacementLocal[(int)d];
        // Reconstruct the actual placed rectangle's nine absolute anchors from its top-left.
        var expected = new Point2D(result.PlacementTopLeft.X+localD.X,result.PlacementTopLeft.Y+(system==S.Screen?localD.Y:-localD.Y));
        Assert.Equal(expected,result.ResultPoint);
        Assert.Equal(target,new(result.PlacementTopLeft.X+localC.X,result.PlacementTopLeft.Y+(system==S.Screen?localC.Y:-localC.Y)));
        Assert.Equal(Absolute(b,system),result.TargetPoint);
        if(c==d) Assert.Equal(result.TargetPoint,result.ResultPoint);
    }
    [Theory, MemberData(nameof(PointCombinations))]
    public void GeometricProperties(S system,A a,A b)
    {
        var r=Request(13.25m,-7.5m,input:a,target:b,system:system); var p=Calculator.Calculate(r).TargetPoint;
        var reverse = r with {Reference=new Rectangle2D(p,r.Reference.Size),InputAnchor=b,TargetAnchor=a};
        Assert.Equal(r.Reference.Position,Calculator.Calculate(reverse).TargetPoint);
        var identity=r with{TargetAnchor=a}; Assert.Equal(r.Reference.Position,Calculator.Calculate(identity).TargetPoint);
        var shifted=r with{Reference=new Rectangle2D(new(r.Reference.Position.X+23,r.Reference.Position.Y-17),r.Reference.Size)};
        Assert.Equal(new(p.X+23,p.Y-17),Calculator.Calculate(shifted).TargetPoint);
        Assert.Equal(new(p.X+3,p.Y-5),Calculator.Calculate(r with{Offset=new(3,-5)}).TargetPoint);
        var opposite=Calculator.Calculate(r with{CoordinateSystem=system==S.Screen?S.Cartesian:S.Screen}).TargetPoint;
        Assert.Equal(p.X,opposite.X); Assert.Equal(p.Y-r.Reference.Position.Y,-(opposite.Y-r.Reference.Position.Y));
    }
    [Fact] public void OverflowIsExplicit() => Assert.Throws<OverflowException>(()=>Calculator.Calculate(Request(x:decimal.MaxValue)));
    [Fact] public void InvalidSizesRejected() { Assert.Throws<ArgumentOutOfRangeException>(()=>new Size2D(0,1)); Assert.Throws<ArgumentOutOfRangeException>(()=>new Size2D(1,-1)); Assert.Throws<ArgumentException>(()=>new Rectangle2D(default,default)); }
    [Theory]
    [InlineData("")] [InlineData("-")] [InlineData("+")] [InlineData(".")] [InlineData("-.")] [InlineData("+.")]
    [InlineData("abc")] [InlineData("NaN")] [InlineData("Infinity")] [InlineData("1e10")] [InlineData("1,000")] [InlineData("1.2.3")] [InlineData("--10")] [InlineData("１２")]
    [InlineData("0.00000000000000000000000000001")] [InlineData("1.23456789012345678901234567891")] [InlineData("79228162514264337593543950336")]
    public void InvalidNumbers(string text) => Assert.False(Numeric.Parse(text,out _).IsValid);
    [Theory]
    [InlineData("100","100")] [InlineData("-100","-100")] [InlineData(" +100 ","100")] [InlineData(".5","0.5")] [InlineData("-.5","-0.5")] [InlineData("1.","1")]
    [InlineData("100.0000","100")] [InlineData("-0.0000","0")] [InlineData("-150.5000","-150.5")] [InlineData("0.0000000000000000000000000001","0.0000000000000000000000000001")]
    [InlineData("79228162514264337593543950335","79228162514264337593543950335")]
    public void ValidNumbers(string text,string formatted) { Assert.True(Numeric.Parse(text,out var v).IsValid); Assert.Equal(formatted,Numeric.Format(v)); }
}
