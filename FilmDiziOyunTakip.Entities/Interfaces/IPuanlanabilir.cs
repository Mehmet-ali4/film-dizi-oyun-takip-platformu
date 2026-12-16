namespace FilmDiziOyunTakip.Entities.Interfaces;

/// <summary>
/// Puan verilebilen / ortalama puanı hesaplanabilen nesneler için sözleşme.
/// (Uygulaması sonraki aşamada yapılacak.)
/// </summary>
public interface IPuanlanabilir
{
    /// <summary>Nesneye verilmiş puanların ortalaması; hiç puan yoksa null.</summary>
    double? OrtalamaPuanHesapla();
}
