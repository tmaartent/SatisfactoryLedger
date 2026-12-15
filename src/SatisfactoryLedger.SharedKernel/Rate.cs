using System.Globalization;
using System.Numerics;

namespace SatisfactoryLedger.SharedKernel;

public record Rate: IComparable<Rate> {
    private readonly Fraction _fraction;

    private Rate(BigInteger numerator, BigInteger denominator)
    {
        this._fraction  = new Fraction(numerator, denominator);
    }

    public static Rate FromRecipe(decimal amount, decimal cycleSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cycleSeconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        var amountPerMinute = Fraction.FromDecimal(amount * 60);
        var cycleSecondsFraction = Fraction.FromDecimal(cycleSeconds);

        return new Rate(
            amountPerMinute.Numerator * cycleSecondsFraction.Denominator,
            amountPerMinute.Denominator * cycleSecondsFraction.Numerator);
    }

    public static Rate Of(BigInteger numerator, BigInteger denominator)
    {
        return new Rate(numerator, denominator);
    }

    public static Rate FromExactString(string exact)
    {
        ArgumentNullException.ThrowIfNull(exact);
        string[] parts = exact.Split('/');
        return parts.Length == 2
            ? Of(BigInteger.Parse(parts[0], CultureInfo.InvariantCulture), BigInteger.Parse(parts[1], CultureInfo.InvariantCulture))
            : throw new FormatException($"A rate is written numerator/denominator, not {exact}");
    }

    public static Rate PerMinute(decimal amount)
    {
        var fraction = Fraction.FromDecimal(amount);
        
        return Of(fraction.Numerator, fraction.Denominator);
    }
    
    public static Rate operator +(Rate a, Rate b)
    {
        var newNumerator = (a.Numerator * b.Denominator) + (b.Numerator * a.Denominator);
        var newDenominator = a.Denominator * b.Denominator;
        
        return Of(newNumerator, newDenominator);
    }

    public static Rate operator -(Rate a, Rate b)
    {
        var newNumerator = (a.Numerator * b.Denominator) - (b.Numerator * a.Denominator);
        var newDenominator = a.Denominator * b.Denominator;
        
        return Of(newNumerator, newDenominator);
    }

    public static Rate Zero => PerMinute(0);
    
    public static Rate operator *(Rate a, int times)
    {
        var newNumerator = a.Numerator * times;
        var newDenominator = a.Denominator;
        
        return Of(newNumerator, newDenominator);
    }
    
    public static Rate operator *(Rate a, ClockSpeed clockSpeed)
    {
        var newNumerator = a.Numerator * clockSpeed.Numerator;
        var newDenominator = a.Denominator * clockSpeed.Denominator;
        
        return Of(newNumerator, newDenominator);
    }

    public static Rate operator *(Rate a, decimal factor)
    {
        var fraction = Fraction.FromDecimal(factor);

        return Of(a.Numerator * fraction.Numerator, a.Denominator * fraction.Denominator);
    }

    public static bool operator <(Rate a, Rate b)
    {
        return a.CompareTo(b) < 0;
    }
    
    public static bool operator <=(Rate a, Rate b)
    {
        return a.CompareTo(b) <= 0;
    }
    
    public static bool operator >(Rate a, Rate b)
    {
        return a.CompareTo(b) > 0;
    }
    
    public static bool operator >=(Rate a, Rate b)
    {
        return a.CompareTo(b) >= 0;
    }
    
    private BigInteger Numerator => _fraction.Numerator;
    private BigInteger Denominator => _fraction.Denominator;
    
    public int CompareTo(Rate? other)
    {
        return other != null ? (this.Numerator * other.Denominator).CompareTo(other.Numerator * this.Denominator) : 1;
    }

    public decimal ToDecimal()
    {
        return (decimal)Numerator / (decimal)Denominator;
    }

    public double ToDouble()
    {
        return (double)Numerator / (double)Denominator;
    }

    public string ToExactString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Numerator}/{Denominator}");
    }

    public override string ToString()
    {
        var x = Math.Round(this.ToDecimal(), 3, MidpointRounding.AwayFromZero);
        return x.ToString(CultureInfo.InvariantCulture);
    }
}