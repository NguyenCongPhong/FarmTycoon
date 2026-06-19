using System;

/// <summary>
/// Hỗ trợ số tiền lớn (tránh float/double overflow khi tycoon scale lên hàng tỉ/nghìn tỉ).
/// Lưu dưới dạng mantissa * 10^exponent. Ví dụ: 81,000 -> Mantissa=8.1, Exponent=4
/// </summary>
[Serializable]
public struct BigNumber : IComparable<BigNumber>, IEquatable<BigNumber>
{
    public double Mantissa;   // [1.0, 10.0)
    public int Exponent;      // power of 10

    private static readonly string[] Suffixes =
    {
        "", "k", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No",
        "Dc", "Ud", "Dd", "Td", "Qad", "Qid", "Sxd", "Spd", "Ocd", "Nod"
    };

    public BigNumber(double value)
    {
        if (value == 0) { Mantissa = 0; Exponent = 0; return; }
        Exponent = (int)Math.Floor(Math.Log10(Math.Abs(value)));
        Mantissa = value / Math.Pow(10, Exponent);
    }

    public BigNumber(double mantissa, int exponent)
    {
        Mantissa = mantissa;
        Exponent = exponent;
        Normalize();
    }

    private void Normalize()
    {
        if (Mantissa == 0) { Exponent = 0; return; }
        while (Math.Abs(Mantissa) >= 10) { Mantissa /= 10; Exponent++; }
        while (Math.Abs(Mantissa) < 1 && Mantissa != 0) { Mantissa *= 10; Exponent--; }
    }

    public static BigNumber operator +(BigNumber a, BigNumber b)
    {
        if (a.Exponent > b.Exponent)
            return new BigNumber(a.Mantissa + b.Mantissa * Math.Pow(10, b.Exponent - a.Exponent), a.Exponent);
        return new BigNumber(b.Mantissa + a.Mantissa * Math.Pow(10, a.Exponent - b.Exponent), b.Exponent);
    }

    public static BigNumber operator -(BigNumber a, BigNumber b)
    {
        if (a.Exponent > b.Exponent)
            return new BigNumber(a.Mantissa - b.Mantissa * Math.Pow(10, b.Exponent - a.Exponent), a.Exponent);
        return new BigNumber(b.Mantissa - a.Mantissa * Math.Pow(10, a.Exponent - b.Exponent), b.Exponent);
    }

    public static BigNumber operator *(BigNumber a, double multiplier)
        => new BigNumber(a.Mantissa * multiplier, a.Exponent);

    public static BigNumber operator *(BigNumber a, BigNumber b)
        => new BigNumber(a.Mantissa * b.Mantissa, a.Exponent + b.Exponent);

    public int CompareTo(BigNumber other)
    {
        if (Exponent != other.Exponent) return Exponent.CompareTo(other.Exponent);
        return Mantissa.CompareTo(other.Mantissa);
    }

    public static bool operator >=(BigNumber a, BigNumber b) => a.CompareTo(b) >= 0;
    public static bool operator <=(BigNumber a, BigNumber b) => a.CompareTo(b) <= 0;
    public static bool operator >(BigNumber a, BigNumber b) => a.CompareTo(b) > 0;
    public static bool operator <(BigNumber a, BigNumber b) => a.CompareTo(b) < 0;
    public bool Equals(BigNumber other) => Mantissa == other.Mantissa && Exponent == other.Exponent;
    public override bool Equals(object obj) => obj is BigNumber n && Equals(n);
    public override int GetHashCode() => HashCode.Combine(Mantissa, Exponent);

    public override string ToString()
    {
        int suffixIndex = Exponent / 3;
        if (suffixIndex >= Suffixes.Length) suffixIndex = Suffixes.Length - 1;
        double displayValue = Mantissa * Math.Pow(10, Exponent % 3);
        string suffix = Suffixes[suffixIndex];
        return suffixIndex == 0
            ? ((long)displayValue).ToString()
            : $"{displayValue:F1}{suffix}";
    }

    public static implicit operator BigNumber(double v) => new BigNumber(v);
    public static implicit operator BigNumber(float v) => new BigNumber(v);
    public static implicit operator BigNumber(long v) => new BigNumber(v);
    public static implicit operator BigNumber(int v) => new BigNumber(v);
    public double ToDouble() => Mantissa * Math.Pow(10, Exponent);

    public string Serialize() => $"{Mantissa}|{Exponent}";
    public static BigNumber Deserialize(string s)
    {
        var parts = s.Split('|');
        return new BigNumber(double.Parse(parts[0]), int.Parse(parts[1]));
    }

    public static BigNumber Zero => new BigNumber(0, 0);
}