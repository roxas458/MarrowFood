using System;
namespace MarrowFood.Core
{
    // Plane in a unit cylinder: x*x+z*z <= 1, -1 <= y <= 1.
    public static class SurfaceMath
    {
        private static double Cdf(double t)
        {
            if(t<=-1) return 0;
            if(t>=1) return 1;
            return .5+(Math.Asin(t)+t*Math.Sqrt(Math.Max(0,1-t*t)))/Math.PI;
        }
        private static double Integral(double t)
        {
            if(t<=-1) return 0;
            if(t>=1) return t;
            double s=Math.Sqrt(Math.Max(0,1-t*t));
            return .5*t+(t*Math.Asin(t)+s-s*s*s/3)/Math.PI;
        }
        public static double Fraction(double horizontal,double vertical,double offset)
        {
            double a=Check.NonNegative(horizontal,nameof(horizontal));
            double b=Check.NonNegative(vertical,nameof(vertical));
            if(double.IsNaN(offset)||double.IsInfinity(offset)||a+b<=0) throw new ArgumentOutOfRangeException(nameof(offset));
            if(offset<=-a-b) return 0;
            if(offset>=a+b) return 1;
            if(a<1e-8) return Math.Max(0,Math.Min(1,(offset+b)/(2*b)));
            if(b<1e-6*a) return Cdf(offset/a);
            return Math.Max(0,Math.Min(1,a/(2*b)*(Integral((offset+b)/a)-Integral((offset-b)/a))));
        }
        public static double Offset(double horizontal,double vertical,double fill)
        {
            Check.Unit(fill,nameof(fill));
            double a=Check.NonNegative(horizontal,nameof(horizontal)), b=Check.NonNegative(vertical,nameof(vertical));
            if(a+b<=0) throw new ArgumentOutOfRangeException(nameof(horizontal));
            if(fill==0) return -a-b;
            if(fill==1) return a+b;
            if(a<1e-8) return b*(2*fill-1);
            double lo=-a-b,hi=a+b;
            for(int i=0;i<18;i++)
            {
                double mid=(lo+hi)*.5;
                if(Fraction(a,b,mid)<fill) lo=mid; else hi=mid;
            }
            return (lo+hi)*.5;
        }
    }
}