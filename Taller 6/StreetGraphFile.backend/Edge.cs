using System;
using System.Collections.Generic;
using System.Text;

namespace StreetGraphFile.backend
{
    public readonly record struct Edge<T>(T From, T To, double Weight = 1)
    {
        public override string ToString() => Weight == 1 ? $"{From} -> {To}" : $"{From} -> {To} ({Weight})";
    }
}
