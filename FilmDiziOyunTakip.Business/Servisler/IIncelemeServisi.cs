using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>Puan ve inceleme işlemlerinin sözleşmesi.</summary>
public interface IIncelemeServisi
{
    Task<Inceleme> EkleAsync(int icerikId, int puan, string? metin = null);
    Task GuncelleAsync(int incelemeId, int puan, string? metin = null);
    Task SilAsync(int incelemeId);

    /// <summary>Bir içeriğin incelemelerini yeniden eskiye getirir.</summary>
    Task<List<Inceleme>> IcerigeGoreListeleAsync(int icerikId);
}
