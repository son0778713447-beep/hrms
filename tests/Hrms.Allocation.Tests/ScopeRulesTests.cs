using Hrms.Modules.Allocation.Domain;
using Xunit;

namespace Hrms.Allocation.Tests;

public class ScopeRulesTests
{
    private static readonly Guid Nv1 = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid Nv2 = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid Nv3 = Guid.Parse("22222222-2222-2222-2222-222222222203");

    [Fact]
    public void Tat_ca_id_trong_pham_vi_ket_qua_rong()
        => Assert.Empty(ScopeRules.OutsideScope([Nv3], [Nv3, Nv2]));

    [Fact]
    public void Mot_id_ngoai_pham_vi_tra_ve_dung_id_do()
    {
        // PM chi duoc xem Nv3, nhung hoi them Nv1.
        var v = ScopeRules.OutsideScope([Nv3, Nv1], [Nv3]);

        Assert.Equal(new[] { Nv1 }, v);
    }

    [Fact]
    public void Nhieu_id_ngoai_pham_vi_giu_thu_tu_trong_yeu_cau()
    {
        var v = ScopeRules.OutsideScope([Nv2, Nv3, Nv1], [Nv3]);

        Assert.Equal(new[] { Nv2, Nv1 }, v);
    }

    [Fact]
    public void Yeu_cau_rong_la_hop_le()
        => Assert.Empty(ScopeRules.OutsideScope([], [Nv3]));

    [Fact]
    public void Pham_vi_rong_thi_moi_id_deu_ngoai_pham_vi()
    {
        // PM chua quan ly du an nao: hoi ai cung bi tu choi.
        var v = ScopeRules.OutsideScope([Nv1, Nv2], []);

        Assert.Equal(new[] { Nv1, Nv2 }, v);
    }

    [Fact]
    public void Id_trung_lap_trong_yeu_cau_chi_bao_mot_lan()
    {
        var v = ScopeRules.OutsideScope([Nv1, Nv1, Nv1], [Nv3]);

        Assert.Equal(new[] { Nv1 }, v);
    }

    [Fact]
    public void Pham_vi_co_id_trung_lap_van_cho_phep_dung()
        => Assert.Empty(ScopeRules.OutsideScope([Nv3], [Nv3, Nv3]));
}