using PortfoyTakip.Portfoyler;

namespace PortfoyTakip.YapayZeka;

// Yapay zeka servislerinin uyduğu ortak yapı. Servis değişirse yalnızca yeni bir sınıf yazılır.
public interface IYapayZekaServisi
{
    // Cümledeki alış ve satışları bulur. Kayıt yapmaz, yalnızca bilgileri çıkarır.
    Task<CumleSonucu> CumleyiCozAsync(string cumle);

    // Hesaplanmış portföy özetini sade bir dille yorumlar.
    Task<PortfoyYorumu> PortfoyuYorumlaAsync(PortfoyOzeti ozet);
}
