using System;
using System.Collections.Generic;
using UnityEngine;

// Board rules are kept separate from the models and the menu.
public static class TaflRules11
{
    public const int Size = 11;
    public const int Empty = 0, White = 1, Black = 2, King = 3;
    public static readonly Vector2Int Throne = new Vector2Int(5, 5);
    public static readonly Vector2Int[] Directions =
        { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    public struct Move
    {
        public Vector2Int from, to;
        public Move(Vector2Int from, Vector2Int to) { this.from = from; this.to = to; }
    }

    public static bool Inside(Vector2Int p)
    { return p.x >= 0 && p.x < Size && p.y >= 0 && p.y < Size; }

    public static bool Corner(Vector2Int p)
    { return (p.x == 0 || p.x == Size - 1) && (p.y == 0 || p.y == Size - 1); }

    public static int Side(int piece) { return piece == King ? Black : piece; }
    public static int Other(int side) { return side == White ? Black : White; }
    public static int At(int[,] board, Vector2Int p) { return Inside(p) ? board[p.x, p.y] : Empty; }

    public static int[,] StartingBoard()
    {
        int[,] board = new int[Size, Size];
        // Eight defenders surround the king, with four more on the cross.
        for (int x = 4; x <= 6; x++)
            for (int z = 4; z <= 6; z++)
                board[x,z] = Black;
        board[5,5] = King;
        foreach (Vector2Int d in Directions)
        {
            Vector2Int guard = Throne + d * 2;
            board[guard.x,guard.y] = Black;
            // Three white pieces along each edge and one just inside.
            Vector2Int edge = Throne + d * 5;
            Vector2Int across = new Vector2Int(d.y, -d.x);
            for (int i = -1; i <= 1; i++)
            {
                Vector2Int p = edge + across * i;
                board[p.x,p.y] = White;
            }
            Vector2Int inner = edge - d;
            board[inner.x,inner.y] = White;
        }
        return board;
    }

    public static bool Legal(int[,] b, Vector2Int from, Vector2Int to)
    {
        if (!Inside(from) || !Inside(to) || from == to || At(b,from) == Empty ||
            At(b,to) != Empty || (from.x != to.x && from.y != to.y)) return false;
        // As in the original prototype, nobody can stop on the vacant throne.
        // Only the king can stop in an escape corner.
        if (to == Throne || (Corner(to) && At(b,from) != King)) return false;
        Vector2Int d = new Vector2Int(Math.Sign(to.x-from.x), Math.Sign(to.y-from.y));
        for (Vector2Int p = from+d; p != to; p += d)
            if (At(b,p) != Empty) return false;
        return true;
    }

    public static List<Move> Moves(int[,] b, int side)
    {
        var result = new List<Move>();
        for (int x=0; x<Size; x++)
            for (int z=0; z<Size; z++)
            {
                var from = new Vector2Int(x,z);
                if (Side(b[x,z]) != side) continue;
                foreach (Vector2Int d in Directions)
                    for (Vector2Int p=from+d; Inside(p) && At(b,p)==Empty; p+=d)
                        if (p != Throne && (!Corner(p) || b[x,z]==King))
                            result.Add(new Move(from,p));
            }
        return result;
    }

    static bool Support(int[,] b, Vector2Int p, int side)
    {
        if (!Inside(p)) return false;
        int v=At(b,p);
        return Side(v)==side || (v==Empty && (Corner(p) || p==Throne));
    }

    // Apply a move, then remove ordinary pieces trapped between two supports.
    public static List<Vector2Int> Apply(int[,] b, Move move)
    {
        int v=At(b,move.from), side=Side(v);
        b[move.from.x,move.from.y]=Empty;
        b[move.to.x,move.to.y]=v;
        var taken=new List<Vector2Int>();
        foreach (Vector2Int d in Directions)
        {
            Vector2Int enemy=move.to+d, support=enemy+d;
            int e=At(b,enemy);
            if (e!=King && Side(e)==Other(side) && Support(b,support,side))
                taken.Add(enemy);
        }
        foreach (Vector2Int p in taken) b[p.x,p.y]=Empty;
        return taken;
    }

    public static Vector2Int FindKing(int[,] b)
    {
        for(int x=0;x<Size;x++) for(int z=0;z<Size;z++)
            if(b[x,z]==King) return new Vector2Int(x,z);
        return new Vector2Int(-1,-1);
    }

    // The king needs four attackers on the throne, three beside it,
    // or two opposite supports anywhere else.
    public static bool KingCaptured(int[,] b)
    {
        Vector2Int p=FindKing(b);
        if(!Inside(p)) return true;
        if(Corner(p)) return false;
        int distance=Math.Abs(p.x-Throne.x)+Math.Abs(p.y-Throne.y);
        if(distance<=1)
        {
            foreach (Vector2Int d in Directions)
                if(p+d!=Throne && At(b,p+d)!=White) return false;
            return true;
        }
        return (Support(b,p+Vector2Int.left,White) && Support(b,p+Vector2Int.right,White)) ||
               (Support(b,p+Vector2Int.up,White) && Support(b,p+Vector2Int.down,White));
    }

    public static int Winner(int[,] b, int movedSide)
    {
        if(Corner(FindKing(b))) return Black;
        if(movedSide==White && KingCaptured(b)) return White;
        return Empty;
    }

    static int DistanceToCorner(Vector2Int p)
    {
        return Math.Min(p.x,Size-1-p.x)+Math.Min(p.y,Size-1-p.y);
    }

    static int EscapeRoutes(int[,] b)
    {
        Vector2Int k=FindKing(b);
        if(!Inside(k)) return 0;
        int n=0;
        foreach(Vector2Int p in new[]{new Vector2Int(0,0),new Vector2Int(0,10),new Vector2Int(10,0),new Vector2Int(10,10)})
            if(Legal(b,k,p)) n++;
        return n;
    }

    // Test possible moves on a copy so the AI never changes the live board.
    public static Move ChooseMove(int[,] b, int side, List<Move> choices, System.Random random)
    {
        Move best=choices[0];
        double bestScore=double.NegativeInfinity;
        foreach(Move m in choices)
        {
            int[,] next=(int[,])b.Clone();
            int count=Apply(next,m).Count;
            int winner=Winner(next,side);
            if(winner==side) return m;
            Vector2Int k=FindKing(next);
            double score=count*24 + random.NextDouble()*2;
            if(side==Black)
            {
                score += (10-DistanceToCorner(k))*2 + EscapeRoutes(next)*12;
                if(KingCaptured(next)) score-=80;
                // Penalize a move if an attacker could immediately trap the king.
                foreach(Move reply in Moves(next,White))
                {
                    if(Math.Abs(reply.to.x-k.x)+Math.Abs(reply.to.y-k.y)!=1) continue;
                    int[,] test=(int[,])next.Clone();
                    Apply(test,reply);
                    if(KingCaptured(test)) { score-=150; break; }
                }
            }
            else
            {
                score -= EscapeRoutes(next)*150;
                int adjacent=0;
                foreach(Vector2Int d in Directions) if(At(next,k+d)==White) adjacent++;
                score += adjacent*7;
                score += (Math.Abs(m.from.x-k.x)+Math.Abs(m.from.y-k.y)-
                          Math.Abs(m.to.x-k.x)-Math.Abs(m.to.y-k.y))*0.6;
            }
            if(score>bestScore) { bestScore=score; best=m; }
        }
        return best;
    }

    public static string PositionKey(int[,] b, int turn)
    {
        var key=new System.Text.StringBuilder(122);
        key.Append(turn);
        for(int x=0;x<Size;x++) for(int z=0;z<Size;z++) key.Append(b[x,z]);
        return key.ToString();
    }
}
