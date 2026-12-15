using System.Diagnostics;
using System.Text;
using RegForge.Core.Generators.Rtl;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>Drive monitor pins independently of adapter stimulus and inspect the published WaveForge records.</summary>
public sealed class WaveForgeTransactionTests
{
    [Fact]
    public async Task MatchesAcceptedTransfersUnderOverlapStallsAndReset()
    {
        var block = new RegisterBlock { Name = "sample", AddrWidth = 8, Reset = ResetStyle.AsyncLow, CdcBridge = true,
            SpiSlaveEnabled = true, ExtChipAdapterEnabled = true };
        block.Buses.Clear();
        block.Buses.AddRange(Enum.GetValues<BusProtocol>());
        var sv = new StringBuilder("`timescale 1ns/1ps\nmodule probe;\n");
        WaveForgeTags.Open(sv, "probe");
        sv.AppendLine("""
            reg clk=0, rst_n=0;
            always #5 clk = !clk;
            reg req_valid=0, req_ready=0, req_write=0, resp_valid=0, resp_err=0;
            reg [7:0] req_addr=0;
            sample_wf_spi_bus spi(.*);
            reg cdc_req_valid=0, cdc_req_ready=0, cdc_req_write=0, cdc_resp_valid=0, cdc_resp_err=0, cdc_timeout=0;
            reg [7:0] cdc_req_addr=0;
            wire axil_aresetn=rst_n, apb_presetn=rst_n;
            reg axil_awvalid=0, axil_awready=1, axil_wvalid=0, axil_wready=1, axil_bvalid=0, axil_bready=0;
            reg axil_arvalid=0, axil_arready=1, axil_rvalid=0, axil_rready=0;
            reg [1:0] axil_bresp=0, axil_rresp=0;
            reg [7:0] axil_awaddr=0, axil_araddr=0;
            reg apb_psel=0, apb_penable=0, apb_pready=0, apb_pwrite=0, apb_pslverr=0;
            reg [7:0] apb_paddr=0;
            wire s_axi_aclk=clk, s_axi_aresetn=rst_n;
            reg s_axi_awvalid=0, s_axi_awready=1, s_axi_bvalid=0, s_axi_bready=0;
            reg s_axi_arvalid=0, s_axi_arready=1, s_axi_rvalid=0, s_axi_rready=0, s_axi_rlast=0;
            reg [7:0] s_axi_awaddr=0, s_axi_araddr=0;
            reg [5:0] s_axi_awid=45, s_axi_bid=45, s_axi_arid=34, s_axi_rid=34;
            reg [1:0] s_axi_bresp=0, s_axi_rresp=0;
            sample_wf_axi4_full #(.ID_W(6)) axi(.*);
            reg risc_req_i=0, risc_gnt_o=0, risc_we_i=0, risc_rvalid_o=0, risc_err_o=0;
            reg [7:0] risc_addr_i=0;
            sample_wf_risc_slave risc(.*);
            wire wb_clk_i=clk, wb_rst_i=!rst_n;
            reg wb_cyc_i=0, wb_stb_i=0, wb_we_i=0, wb_ack_o=0, wb_err_o=0;
            reg [7:0] wb_adr_i=0;
            sample_wf_wishbone wb(.*);
            wire clk_i=clk, rst_ni=rst_n;
            reg tl_a_valid=0, tl_a_ready=0, tl_d_valid=0, tl_d_ready=0, tl_d_error=0;
            reg [2:0] tl_a_opcode=4;
            reg [7:0] tl_a_address=0;
            reg [4:0] tl_a_source=17, tl_d_source=17;
            sample_wf_tlul #(.SRC_W(5)) tl(.*);
            """);
        WaveForgeTransactions.Append(sv, block);
        sv.AppendLine("""
            // Read stable values on falling edges. This checks the wire format,
            // including the sequence stamped into both the tag and its companion.
            task automatic check(input [63:0] tag, fields, input [15:0] n, input [7:0] kind, input [31:0] key);
              if (tag[63:32] !== 32'h57470001 || tag[15:0] !== n ||
                  fields !== {kind, 8'd0, n, key})
                $fatal(1,"tag=%h fields=%h expected ordinal=%d kind=%d key=%d",tag,fields,n,kind,key);
            endtask
            `define MATCH(P,N,K,V) check(P.wf_tag, P.wf_fields, N, K, V)
            initial begin
              @(negedge clk); rst_n=1;
              req_valid=1; risc_req_i=1; tl_a_valid=1; cdc_req_valid=1;
              repeat(3) @(negedge clk);
              if (rf_wf_direct_0.wf_tag !== 0 || spi.rf_wf_spi_0.wf_tag !== 0 || risc.rf_wf_risc_0.wf_tag !== 0 ||
                  tl.rf_wf_tlul.wf_tag !== 0 || rf_wf_cdc_0.wf_tag !== 0) $fatal(1,"tag during stall");
              req_ready=1; risc_gnt_o=1; tl_a_ready=1; cdc_req_ready=1;
              apb_psel=1; axil_wvalid=1; axil_arvalid=1; wb_cyc_i=1; wb_stb_i=1; s_axi_arvalid=1;
              @(negedge clk);
              `MATCH(rf_wf_direct_0,1,2,1);
              `MATCH(spi.rf_wf_spi_0,1,2,1);
              `MATCH(rf_wf_axil_write,1,2,1);
              `MATCH(rf_wf_axil_read,1,2,1);
              `MATCH(rf_wf_cdc_0,1,2,1);
              `MATCH(axi.rf_wf_axi_read,1,2,1);
              `MATCH(risc.rf_wf_risc_0,1,2,1);
              `MATCH(wb.rf_wf_wishbone,1,2,1);
              `MATCH(tl.rf_wf_tlul,1,2,1);
              `MATCH(rf_wf_apb,1,2,1);
              // Complete one transfer and accept another on the same tick.
              resp_valid=1; req_write=1; risc_rvalid_o=1; tl_a_valid=0; cdc_req_valid=0;
              apb_penable=1; axil_wvalid=0; axil_arvalid=0; axil_awvalid=1; axil_awaddr=8'h34;
              s_axi_arvalid=0; s_axi_rvalid=1; s_axi_rready=1; s_axi_rresp=2;
              @(negedge clk);
              `MATCH(rf_wf_direct_0,2,3,1);
              `MATCH(spi.rf_wf_spi_0,2,3,1);
              `MATCH(spi.rf_wf_spi_1,1,2,1);
              `MATCH(rf_wf_direct_1,1,2,1);
              `MATCH(risc.rf_wf_risc_0,2,3,1);
              `MATCH(risc.rf_wf_risc_1,1,2,1);
              if (rf_wf_axil_write.accepted_address !== 8'h34) $fatal(1,"lost AW after W");
              req_valid=0; risc_req_i=0; axil_awvalid=0;
              axil_bvalid=1; axil_rvalid=1; tl_d_valid=1;
              s_axi_rlast=1; s_axi_rready=0; s_axi_rresp=0;
              @(negedge clk);
              `MATCH(rf_wf_direct_1,2,3,1);
              `MATCH(spi.rf_wf_spi_1,2,3,1);
              `MATCH(risc.rf_wf_risc_1,2,3,1);
              resp_valid=0; risc_rvalid_o=0;
              repeat(4) @(negedge clk);
              `MATCH(rf_wf_axil_read,1,2,1);
              `MATCH(rf_wf_axil_write,1,2,1);
              `MATCH(rf_wf_apb,1,2,1);
              `MATCH(wb.rf_wf_wishbone,1,2,1);
              `MATCH(axi.rf_wf_axi_read,1,2,1);
              `MATCH(tl.rf_wf_tlul,1,2,1);
              axil_bready=1; axil_rready=1; apb_pready=1; cdc_resp_valid=1; cdc_timeout=1;
              wb_err_o=1; s_axi_rready=1; tl_d_ready=1; tl_d_source=1;
              @(negedge clk);
              `MATCH(rf_wf_axil_read,2,3,1);
              `MATCH(rf_wf_axil_write,2,3,1);
              `MATCH(rf_wf_apb,2,3,1);
              `MATCH(wb.rf_wf_wishbone,2,3,1);
              `MATCH(rf_wf_cdc_0,2,3,1);
              `MATCH(axi.rf_wf_axi_read,2,3,1);
              if ({axi.rf_wf_axi_read.wf_text1,axi.rf_wf_axi_read.wf_text0} !== "AXI4 read error")
                $fatal(1,"lost non-final beat error");
              `MATCH(tl.rf_wf_tlul,2,1,0);
              tl_d_source=17; wb_cyc_i=0; wb_stb_i=0; wb_err_o=0; cdc_resp_valid=0;
              apb_psel=0; axil_bvalid=0; axil_rvalid=0; s_axi_rvalid=0;
              s_axi_awvalid=1; req_valid=1;
              @(negedge clk);
              `MATCH(tl.rf_wf_tlul,3,3,1);
              `MATCH(axi.rf_wf_axi_write,1,2,1);
              `MATCH(rf_wf_direct_0,3,2,2);
              req_valid=0; resp_valid=1; tl_d_valid=0; s_axi_awvalid=0; s_axi_bvalid=1;
              @(negedge clk);
              `MATCH(axi.rf_wf_axi_write,1,2,1);
              `MATCH(rf_wf_direct_0,4,3,2);
              resp_valid=0; s_axi_bready=1; s_axi_bid=13;
              @(negedge clk);
              `MATCH(axi.rf_wf_axi_write,2,1,0);
              s_axi_bid=45; axil_arvalid=1;
              @(negedge clk);
              `MATCH(axi.rf_wf_axi_write,3,3,1);
              `MATCH(rf_wf_axil_read,3,2,2);
              rst_n=0;
              repeat(2) @(negedge clk);
              `MATCH(rf_wf_axil_read,4,3,2);
              $display("RF_WF_PASS"); $finish;
            end
            `undef MATCH
            endmodule
            """);
        WaveForgeTransactions.AppendAdapters(sv, block);
        WaveForgeTags.Close(sv);
        await Simulate(sv.ToString(), "probe", "RF_WF_PASS");
    }

    private static async Task Simulate(string source, string top, string marker)
    {
        var directory = Directory.CreateTempSubdirectory("rf-waveforge-");
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "probe.sv"), source);
            await Run("iverilog", "-g2012", "-Wall", "-DWAVEFORGE_TAGS", "-s", top, "-o", "probe.vvp", "probe.sv");
            Assert.Contains(marker, await Run("vvp", "probe.vvp"));
        }
        finally { directory.Delete(recursive: true); }

        async Task<string> Run(string tool, params string[] args)
        {
            var start = new ProcessStartInfo(tool)
            {
                WorkingDirectory = directory.FullName, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (string arg in args) start.ArgumentList.Add(arg);
            using var child = Process.Start(start) ?? throw new IOException(tool);
            var stdout = child.StandardOutput.ReadToEndAsync();
            var stderr = child.StandardError.ReadToEndAsync();
            try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(2)); }
            catch (TimeoutException) { child.Kill(entireProcessTree: true); throw; }
            string log = await stdout + await stderr;
            Assert.True(child.ExitCode == 0, $"{tool} failed: {log}");
            Assert.DoesNotContain("warning:", log, StringComparison.OrdinalIgnoreCase);
            return log;
        }
    }
}
