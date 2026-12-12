using System.Collections;
using ACadSharp;
using ACadSharp.Objects;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Reading;

/// <summary>문서 안 최대 핸들 계산(architecture 3.4). 블록 레코드와 그 안 엔티티, 테이블 항목, 사전·비그래픽 객체를 훑는다.</summary>
internal static class HandleScanner
{
    public static ulong MaxHandle(CadDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var scan = new Scan();
        scan.VisitHandle(document.Handle);
        scan.Table(document.AppIds);
        scan.Table(document.BlockRecords);
        scan.Table(document.DimensionStyles);
        scan.Table(document.Layers);
        scan.Table(document.LineTypes);
        scan.Table(document.TextStyles);
        scan.Table(document.UCSs);
        scan.Table(document.Views);
        scan.Table(document.VPorts);
        foreach (var record in document.BlockRecords)
        {
            scan.Record(record);
        }

        scan.Dictionary(document.RootDictionary);
        scan.Objects(document.Layouts);
        scan.Objects(document.Groups);
        return scan.Max;
    }

    private sealed class Scan
    {
        private readonly HashSet<CadObject> _dicts = new(ReferenceEqualityComparer.Instance);

        public ulong Max { get; private set; }

        public void VisitHandle(ulong handle)
        {
            if (handle > Max)
            {
                Max = handle;
            }
        }

        public void Visit(CadObject? obj)
        {
            if (obj is not null && obj.Handle > Max)
            {
                Max = obj.Handle;
            }
        }

        public void Table(IEnumerable table)
        {
            if (table is CadObject self)
            {
                Visit(self);
            }

            foreach (var item in table)
            {
                Visit(item as CadObject);
            }
        }

        public void Objects(IEnumerable items)
        {
            Visit(items as CadObject);
            foreach (var item in items)
            {
                if (item is CadDictionary d)
                {
                    Dictionary(d);
                }
                else
                {
                    Visit(item as CadObject);
                }
            }
        }

        public void Record(ACadSharp.Tables.BlockRecord record)
        {
            Visit(record);
            Visit(record.BlockEntity);
            Visit(record.BlockEnd);
            Visit(record.Layout);
            foreach (var entity in record.Entities)
            {
                Entity(entity);
            }
        }

        public void Dictionary(CadDictionary? dict)
        {
            if (dict is null || !_dicts.Add(dict))
            {
                return;
            }

            Visit(dict);
            foreach (var entry in dict)
            {
                if (entry is CadDictionary child)
                {
                    Dictionary(child);
                }
                else
                {
                    Visit(entry);
                }
            }
        }

        private void Entity(Cad.Entity entity)
        {
            Visit(entity);
            Dictionary(entity.XDictionary);
            switch (entity)
            {
                case Cad.Insert insert:
                    foreach (var attr in insert.Attributes)
                    {
                        Visit(attr);
                    }

                    Visit(insert.Attributes.Seqend);
                    break;
                case Cad.Polyline2D poly:
                    foreach (var v in poly.Vertices)
                    {
                        Visit(v);
                    }

                    Visit(poly.Vertices.Seqend);
                    break;
                case Cad.Polyline3D poly3:
                    foreach (var v in poly3.Vertices)
                    {
                        Visit(v);
                    }

                    Visit(poly3.Vertices.Seqend);
                    break;
                default:
                    break;
            }
        }
    }
}
