# Verification evidence

## SVD device declarations and byte order

RF-SVD-DEVICE-LOSSES (G63). Tested tree `dfa5f2a63b9784bfc8f5a19730d6d79a0c1d7720` before this entry. On Windows with .NET SDK 11.0.101, run `./scripts/verify_all.ps1 -CoverageDirectory $coverage` in Release with a new directory, DOTNET_PROCESSOR_COUNT=2, the external tools below and CsCheck seed 0N0XIzNsQ0O2. All eight gates passed. All 845 managed tests and 22 Python tests passed without skips. Coverlet measured 20411/21797 lines and 13298/16841 branches in managed code. RecordDeviceMetadata and its local helpers had full line coverage. The Scalars helper had 83.33% branch coverage. External programs and hardware are outside these measurements.

Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~XmlLossTests` with REGFORGE_SVD_XSD set. All 19 cases passed, including schema validation, both SAU regions in the repeated-region test, four CPU endian values and 256 seeded XML variations. The CLI rejected device.svd with TR201, preserved a pre-existing destination hash and emitted the same 20 source-located losses on explicit approval. See [translation](translate.md) for scope.

The Stryker.NET 5.2.0 experiment used the isolated SVD reader procedure below, concurrency one, the RecordDeviceMetadata source span and the XmlLossTests filter. The report recorded 29 killed, one timeout, three compile errors and six ignored mutations in the method. Replaying the timed-out mutation separately by replacing the attribute prefix @ with an empty string in the scratch reader failed DeviceDeclarationsUseTheirOwnLocationsAndSurviveLossReview at the SAU enabled attribute assertion. The automated timeout alone did not establish detection.

## HDL and interchange acceptance checks

The eight gates passed on tree `905e94e513312f428402c4cd3b2babdc2498cfb1`. Run `./scripts/verify_all.ps1 -CoverageDirectory $coverage` with a new directory, Windows .NET 11.0.101 Release, DOTNET_PROCESSOR_COUNT=2, the five external paths in translate.md, systemrdl-compiler 1.33.0, OpenTitan 3310e7c95d00 with uart.hjson and CsCheck seed 0N0XIzNsQ0O2. All 836 managed and 22 Python tests passed without skips. Coverlet measured 20390/21771 managed lines and 13250/16821 branches. HDL, scripts and vendor software are outside that scope.

Tree `464c0dfdcb4296ef95a5056e66c2ebb3f22ac300` adds two XML tests after the gates. All 15 cases passed with `dotnet test tests/RegForge.Tests -c Release --filter "FullyQualifiedName~XmlLossTests|FullyQualifiedName~OpenTitanSignalTests|FullyQualifiedName~SystemRdlMatrixTests|FullyQualifiedName~PlatformDesignerTests" --collect "XPlat Code Coverage"`. RecordSvdControls measured 100% lines and 98.14% branches in this focused run. The two trees precede this evidence entry.

| Issue | Evidence and limits |
| --- | --- |
| G91, #107 | RF-HDL-REPLAY and RF-ROUTE-ECC. The shared conformance command in examples/verification/README.md passed. SystemVerilog and VHDL replayed 8197 GPIO, 8215 SpaceWire and 1025 masked-event requests each. All three induction checks passed under GHDL 4.1.0 and Yosys 0.33. All four adapter traces passed 2053 requests each. Yosys lowered synchronizer memories into registers. The SystemVerilog route passed all 780 storage faults and detected missing data repair at mask 1. See HDL_CHECKS.md for nonshared modes. |
| G53, #69 | RF-EXCHANGE-HIERARCHY. SystemRdlMatrixTests checked all twelve addresses, masks and resets from the independent elaborator. Invalid parameter and stride produced no output. This qualifies the external corpus, not unrestricted native language support. |
| G62, #78 | RF-EXCHANGE-OPENTITAN. OpenTitanSignalTests checked 256 steering and payload vectors. The short window changed vector 95 and the misrouted alert changed 16 vectors. Existing array, REGWEN, shadow and upstream header tests ran. No complete TL-UL system equivalence is claimed. |
| G63, #79 | RF-EXCHANGE-LOSS. The CLI rejected effects.svd with TR201 and four original token positions, preserving the existing destination hash. Explicit approval produced an exchange file. XmlLossTests exercised 256 seeded XML comment and truncation variations. Other source languages require their own property inventories. |
| G68, #84 | RF-EXCHANGE-PLATFORM. Both recipes generated. The catalog command in translate.md passed on Vivado 2026.1 for xc7a12ticsg325-1L with 28 ports and 19 AXI mappings. Five warnings concerned the description, clock frequency and product guide. PlatformDesignerTests checked metadata and four negative edits. A real qsys-script import remains open. Use check_platform_designer.tcl as described in examples/verification/README.md. |

### Mutation scope for the SVD reader

Stryker.NET 5.2.0 encountered definite-assignment errors and discarded the target method during the whole-core attempt. That worker was stopped. The focused experiment compiled RegisterXml.cs in a separate assembly with friend access to the built core. An IRegisterImporter adapter forwarded the input and schema to the same SVD reader under a temporary format name. Use the RecordSvdControls character span, concurrency one and the XmlLossTests filter. Exclude mutation of the pattern guard that otherwise leaves owner unassigned. The first scored run killed 35 mutants, missed seven and left two uncovered. After adding the protection and extension cases, 12 tests killed all 44 runnable mutants in the method. Five compile errors and seven ignored mutants are excluded. This is a method-level result in an isolated harness.

## SpaceWire control and route outputs

RF-SPACEWIRE-PINS (G91). Tested tree 1f0047d28bcf4801d08c625824d6c2f9e27a2d57 before this entry. Run `./scripts/check_conformance.ps1 -Results $results` with a fresh WSL-accessible folder. Both simulators passed all 8215 requests (seed 74129) and detected the disconnected route output on row one. The first attempt missed a bit slice in the mutation pattern, so the harness now checks the injected assignment before simulation. Under Ubuntu 24.04, GHDL 4.1.0 and Yosys 0.33, lock and control induction passed. The wrong SystemVerilog strobe and wrong VHDL start pin each produced mismatch samples 0, 0, 0, 1. See out-formal.md for observation limits. Route output evidence is finite.

Windows .NET SDK 11.0.101 Release. The first `./scripts/verify_all.ps1 -CoverageDirectory $coverage` run timed out in Yosys in IndividualTargetsPartitionAllArtifacts. With a fresh directory, DOTNET_PROCESSOR_COUNT=2 and the five external tool settings from translate.md, all eight gates passed. Used systemrdl-compiler 1.33.0, OpenTitan 3310e7c95d00 with uart.hjson, the SVD and IP-XACT 2014 schemas and CsCheck seed 0N0XIzNsQ0O2. All 824 managed tests and 22 Python tests passed with zero skips. Coverlet measured 20367/21751 lines and 13219/16765 branches in managed code. HDL, F# replay scripts and shell harnesses are outside that measurement.

## Masked event induction

RF-EVENTS-INDUCTION (G91). Tested tree dad72a4c4e76cc8c2aaa799cadbc85bee86f7216 before this entry. On Windows with .NET SDK 11.0.101, run `./scripts/verify_all.ps1 -CoverageDirectory $coverage` with a fresh output directory. All eight gates passed in Release. Managed tests had 804 passes, 0 failures and 20 optional external-tool skips. All 22 Python tests passed. Coverlet measured 20286/21751 managed lines and 13102/16765 branches. It does not instrument the HDL or shell scripts.

Run `./scripts/check_conformance.ps1 -Results $results` with a fresh WSL-accessible directory. Both simulators passed all 1025 masked-event transactions. All four adapter modes passed 2053 requests each (seed 51972). With GHDL 4.1.0 and Yosys 0.33 on Ubuntu 24.04, induction succeeded for GPIO and masked events. In the latter case, the mismatch output was 0, 0, 1, 1 in both four-step counterexamples (ignored mask strobe and dropped hardware set). See out-formal.md for reset and observation limits. Other designs require separate evidence.

## Prove the GPIO backend comparison

RF-GPIO-INDUCTION. Tested tree 5eb148ad08a0656343df19c3d6092a4f3c559a2f before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 824 managed passes, 0 skips. Coverlet managed lines 20366/21751, branches 13195/16765. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

G91. GHDL synthesis rejected a reset-only live input signal as a latch. The generator now supplies its constant reset bits directly and overlays the live pins. tests/conformance/gpio_proof.sh checks temporal induction with Yosys and a separate bounded falsification for a disconnected output. See out-formal.md for model limitations.

Stryker.NET 5.2.0, .NET 11.0.101 Release. Repeated the isolated AccessStimulus experiment from RF-WAVE-CLOSURE using unchanged AccessStimulus.cs and seven AccessStimulusTests, including CsCheck seed 0N0XIzNsQ0O2. With **/AccessStimulus.cs and concurrency one, 111 total mutations yielded 93 killed, two surviving, seven compile errors and nine ignored. No uncovered mutants. The two survivors switch a right shift on ulong to logical shift and drop indentation. Neither changes simulated behavior. Score 97.89% applies only to this file. Run dotnet stryker --config-file ../../scripts/stryker-access.json from tests/RegForge.Tests for the same selection. The measured run used an isolated assembly referencing the earlier compiled model. All seven tests also ran in the final full Release suite with external tool variables configured, including REGFORGE_RDL_PYTHON and REGFORGE_REGTOOL. scripts/check_conformance.ps1 -Results with a fresh folder passed both positive and negative comparisons under Ubuntu 24.04 WSL, GHDL 4.1.0 and Yosys 0.33. Existing startracker simulation emitted a time-zero numeric_std metavalue warning. Yosys reported conversion of synchronizer memories to registers.

## Trace translation losses and audit package ports

RF-ORIGINS-PORTS. Tested tree 8c33612753a90b6b77f092bd1727483f3c446813 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 798 managed passes, 20 skips. Coverlet managed lines 20287/21746, branches 13086/16747. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

G63 and G68. HjsonOriginTests covers original positions, ambiguous and malformed inputs, line endings, UTF-16 and strict rejection. PlatformDesignerTests uses 28 declared pins including 19 AXI mappings. Vivado 2026.1 catalog check on the unchanged channels example at 7a5c114 passed for xc7a12ticsg325-1L with five IP_Flow warnings about description, frequency and product guide. A separate modified-PATH trial reported an initialization error and was excluded. The Platform Designer Tcl probe passed a scratch test double and rejected WDATA width 16. No Intel installation was available. Vendor import remains open. Cross-reader property coverage is incomplete. HjsonOriginTests checks 512 seeded comment, line ending and truncation variants with CsCheck seed 0N0XIzNsQ0O2. A separate Release run with the reference tools enabled passed all 65 tests filtered by HjsonOriginTests, PlatformDesignerTests, OpenTitan or ElaboratedLayoutTests. Coverlet measured 97.46% of lines and 87.06% of branches in the HjsonOrigins.Cursor class in that focused run.

## Preserve sparse enum encodings and window placement

RF-INTERCHANGE-LAYOUT. Tested tree 834346a790aa15979a70bfbf6a03a25d9ecf4aac before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 788 managed passes, 19 skips. Coverlet managed lines 20155/21595, branches 12934/16517. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

G53 and G62. Use the REGFORGE_RDL_PYTHON, REGFORGE_REGTOOL and REGFORGE_REGTOOL_INPUT settings from translate.md. systemrdl-compiler 1.33.0 and OpenTitan 3310e7c95d00 supplied independent elaboration. Sparse enum reset 3 and addresses 0x124, 0x134, 0x224 and 0x234 checked, invalid reset 8 rejected. Regtool -D reported BUF at 0x20, size 20 bytes, CTRL at 0x34. OpenTitanDecodeTests used 8192 combinations of register-side inputs. Bypassing ctrl_regwen_qs on port_0_gated_we in a scratch decoder changed 16 outcomes beginning at vector 550. Icarus 14 reported sensitivity widening and ignored unique case diagnostics on upstream equations. Excludes TL-UL, primitive state and complete language compatibility. The initial local run with optional tools enabled recorded 806 passes and one unrelated three-minute WSL compile timeout in EndianDriverTests. All ten new tests passed there. The complete eight-gate retry used two logical processors with default tool discovery, including the unchanged endian case. The counts above refer to that retry.

## Check concurrent requests across asynchronous clocks

RF-CDC-STRESS. Tested tree ecbd0d35ac32bd5f24c95eca69ee2fa5e0616191 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 781 managed passes, 16 skips. Coverlet managed lines 20152/21587, branches 12928/16505. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

Run dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~CdcContentionTests. Twelve configurations, each with 48 paired requests, 50 reads, 48 writes, 12 kick pulses, 153 overlapping stall cycles and one expected timeout. In a scratch copy of watchdog_ctrl_cdc_bridge.sv, bypassing ar_addr_r in the held AR address selection failed with a stale address at 413 ns. No physical CDC qualification is implied.

## Exercise field values across byte orders and protection

RF-FIELD-CROSS. Tested tree a029b8276e589d25419c7d19fc6140b4f041c825 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 777 managed passes, 16 skips. Coverlet managed lines 20152/21587, branches 12925/16505. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

Run dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~FieldCrossTests. Icarus exercised eight configurations, 196608 writes and as many readbacks. In separate scratch RTL copies on little/little/lsb0, removing the mask strobe qualifier, dropping event set and bypassing the NORMAL lock each produced a mismatch. The campaign is exhaustive over the selected field values and controls only.

## Compare physical outputs after each transfer

RF-HDL-PINS. Tested tree 09bfd1048f10be6a55114a52d3e4136e59da298d before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory with a fresh directory. All eight gates passed. 769 managed passes, 16 skips. Coverlet managed lines 20146/21587, branches 12901/16505. HDL execution is measured separately. StrictDoc export and DocForge manual build passed.

G91. scripts/check_conformance.ps1 -Results with a new directory generated the three fixture traces. After correcting a trailing-space assumption in the new failure matcher, replayed tests/conformance/replay.sh and adapters.sh using the same generated inputs in WSL. Icarus and GHDL 4.1.0 each passed 8197 GPIO (seed 31831), 8215 SpaceWire (74129) and 1025 event transactions. Both rejected the ready and direction pin mutations at row one. GPIO pin checks are limited to this example. See out-vhdl.md for uncovered modes.

## WaveForge coverage 2 of 2 — Reproduce complete example coverage on 2026-12-15

RF-WAVE-CLOSURE. Tested tree 0f390d3a103d0defe952b490198d566907598c6c before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. Enabled REGFORGE_RDL_PYTHON, REGFORGE_SVD_XSD, REGFORGE_IPXACT_XSD, REGFORGE_REGTOOL and REGFORGE_REGTOOL_INPUT. All 785 managed tests and 22 Python tests passed without skips. Lines 20206/21587 and branches 12975/16505. AccessStimulus, FifoStimulus and WriteStimulus together covered 190/196 lines and 154/166 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

Actions 49624441164 confirmed 301/323 on 9f75c0d. WaveClosureTests now checks regeneration and positive hits by ID and label. All 323 original goals were observed, including 122 previously unhit. No exclusions. Icarus 14.0 devel g8b25229ed ran all eleven examples in both modes. On each tagged trace, WaveForge 1fcf4e1 (Cli study trace.vcd tags - bench.sv 0 "1 all") and regforge wave-check agreed on every primary word count, 1615 events. Observed 769 passing comparisons and 687 completed transactions. The general trace validator still accepts incomplete goal coverage.

In separate scratch copies, tie fifo_cmd_fifo_push_o low in io_hub and replace reg_pwm_cfg_next with zero at the minimal_gpio write assignment. Recompile and run the corresponding untagged benches as in examples/waveforge.md. Both failed as expected at FIFO_PUSH_PINS_CMD_FIFO and WR_DATA_PWM_CFG. Malformed trace, unknown assertion and inventory mutation tests also passed.

Stryker.NET 5.2.0 ran with concurrency one. Stopped the isolated full Core attempt after over six minutes without progress beyond initial tests. An initial span filter on a reduced project selected no executable mutants. Retried with scripts/stryker-verification.json settings, mutate **/AccessStimulus.cs, test filter FullyQualifiedName~AccessStimulusTests. Used a separate Release project containing that file referencing the 9f75c0d Core model DLL and only those two test methods. Of 111 mutations, 20 killed, two survived, 73 uncovered, seven compile errors and nine ignored. File score 21.05%. The survivors use logical shift on an unsigned operand and always consult MemDepth, which is one for the tested scalar words. This run exercised hole selection only. No Stryker score for the remaining generators.

## WaveForge coverage 1 of 2 — Trace the original register coverage goals on 2026-12-15

RF-WAVE-INVENTORY. Tested tree 4a3162cbda7777970bcddf9f65ca58fe8aefd971 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 758 managed passes, 16 optional skips, 22 Python passes. Lines 20008/21437, branches 12811/16377. AccessStimulus 49/49 lines and 36/38 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

Baseline 206cab5, Actions run 49598198488. Inventory of 323 goals includes 88 read, 30 write and four write-error gaps. Matched every block, ID and full label to the new wave-check JSON. All 201 previous hits remain, 100 additional hits give 301/323, with six FIFO directions and 16 writes pending. Both Icarus modes passed on all 11. Tagged totals were 637 passing assertions and 609 complete transactions. WaveBinInventoryTests rejected deleted, changed and duplicate goals. AccessStimulusTests used 512 seeded maps and full-window boundary cases. In a scratch copy of uart_periph_regblock.sv change fault_addr_r <= req_addr to latch zero, then run the ordinary Icarus bench. DECODE_ADDR failed with 0 instead of FC as expected. Separate Stryker results deferred to the final milestone.

## WaveForge 5 of 5 — Validate traces and review unhit bins on 2026-12-15

RF-WAVE-REPORT. Tested tree 62377faf67f37132946b202a678c5e4532d8c31e before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 766 .NET passed without skips including all optional reference tools, 22 Python passed. Managed lines 20,012/21,388 and branches 12,822/16,339. WaveCheckCommand 156/166 lines and 173/214 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

The CLI validated all 11 Icarus traces. Compared each report's event count and every declared bin count with WaveForge CLI 1fcf4e1 using study <vcd> tags - <tb.sv> 0 "1 all". All 5,776 events by total and all 323 bin counts agreed. There were 391 passing assertions, 399 matched transactions, 3,283 state transitions, 1,187 coverage events, 106 checkpoints and 11 notes. Of the 323 register and lane goals, 122 had zero hits. Tests reject deliberately injected false, X and Z verdicts despite clean bench counters, damaged vectors, missing data, incorrect source and invalid manifest entries. Mutation checks are directed, with no repository-wide mutation score. See [the worked trace](https://github.com/jeffadickson/RegForge/blob/main/examples/waveforge.md).

## WaveForge 4 of 5 — Trace state and fault recovery on 2026-12-15

RF-WAVE-STATE. Tested tree 1fd9ee6fdf208ffb8b33177d141c9251cf99b69c before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 746 .NET passed, 16 optional interop skips, 22 Python passed. Managed lines 19,796/21,218 and branches 12,575/16,118. WaveForgeTransitions 96/96 lines and 39/39 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

Icarus and WaveForge 1fcf4e1 decoded 3,283 sampled state changes, 106 checkpoints including eleven completions, and 98 fault observations in addition to 1,089 word and lane hits across eleven benches. Both shadow scenarios rejected an isolated mutant that reported recovery before a matching retry. Reset polarity and channel pages 0 and 1 were exercised. These tests do not cover all possible state sequences.

## WaveForge 3 of 5 — Interpret register coverage bins on 2026-12-15

RF-WAVE-BINS. Tested tree 5d7905aab4af7196cff8ebf8fc95adfbbd78fdda before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 744 .NET passed, 16 optional interop skips, 22 Python passed. Managed lines 19,698/21,121 and branches 12,536/16,079. RegisterCoverageGenerator 99/99 lines and 63/65 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

The eleven tagged Icarus runs decoded through WaveForge CLI 1fcf4e1 yielded 1,089 hits on 201 distinct (block, bin) pairs from 323 declared goals. The remaining 122 had no hits. No reachability or functional completeness is implied. Separate tests replayed the register sampler with stalls and errors and verified native and script source anchors.

## WaveForge 2 of 5 — Read assertions and transaction latency on 2026-12-15

RF-WAVE-BUS. Tested tree 0a5030a613192ef00b9b08039c14788f1b9733f7 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 735 .NET passed, 16 optional interop skips, 22 Python passed. Managed lines 19,596/21,013 and branches 12,471/16,006. WaveForgeTransactions 145/145 lines and 54/54 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

Icarus and WaveForge CLI 1fcf4e1 read 391 passing comparisons and 399 matched transactions across the eleven examples. The initial four open final requests motivated the conditional extra observation edge. The synthetic pin test detected seven directed mutations involving backpressure, ID matching, burst handling and key sequencing. The optional adapter tests drive monitor pins separately from generated adapter RTL.

## WaveForge 1 of 5 — Capture a WaveForge trace on 2026-12-15

RF-WAVE-TAGS. Tested tree 4bc399c9018cdc26ff71b13682667e331f1ac1a0 before this entry. Windows .NET 11.0.101 Release. Ran scripts/verify_all.ps1 -CoverageDirectory $out with a fresh folder, all eight gates passed. 734 .NET passed, 16 optional interop skips, 22 Python passed. Managed lines 19,389/20,808 and branches 12,418/15,946. WaveForgeTags 42/42 lines and 2/2 branches. Coverage is Coverlet 10.1.1 on the four managed assemblies only. External processes and HDL are separate. CsCheck seed 0N0XIzNsQ0O2. StrictDoc exported both documents and DocForge built the 101-page manual.

Icarus 14.0 compiled and ran all eleven examples with -g2012 -DWAVEFORGE_TAGS -s <name>_tb. WaveForge CLI 1fcf4e1 study <trace> tags - <bench> 0 "1 all" decoded the reset note and successful completion checkpoint in each capture. The untagged minimal bench produced no trace and reported the same check totals.

## Test audit and failure handling on 2026-12-14

RF-TEST-PUBLICATION, RF-MANIFEST-REPLAY and RF-RFGP-FRAME-CHECKS. Release tree 6b050e6ce6b7e0f0f1def97cbab5eb04340e9752 before adding the discovery table and this entry. Windows, .NET SDK 11.0.101. Ran scripts/verify_all.ps1 -CoverageDirectory $out with the same four external tool families as the byte-order baseline. All eight gates passed. All 749 .NET cases and 22 Python tests passed without skips. The [test inventory](https://github.com/jeffadickson/RegForge/blob/main/docs/test-audit.md) lists the 71 classes, reproduction commands and exclusions. StrictDoc 0.33.1 exported both documents and DocForge built 101 pages.

| Coverlet 10.1.1 scope | Lines before | Lines after | Branches before | Branches after |
| --- | ---: | ---: | ---: | ---: |
| Four managed assemblies | 18,883/20,660 (91.40%) | 19,390/20,758 (93.41%) | 12,008/15,800 (76.00%) | 12,463/15,944 (78.17%) |
| Core | 93.94% | 94.89% | 79.87% | 81.11% |
| CLI | 40.70% | 70.10% | 29.34% | 50.31% |
| HSE | 91.42% | 93.53% | 73.34% | 75.36% |
| Cameo frontend | 84.57% | 84.57% | 61.40% | 61.40% |

The baseline was 90c45f4. Production changes alter the denominators. An earlier settings-only report gave just two covered lines in CameoRegScriptHost despite completed frontend tests. Excluded that report and reran with explicit XPlat collection, matching the baseline collector invocation. CLI Program.cs reached 332/486 lines and 248/507 branches. Remaining gaps include PackingCost (32/135 lines), CameoRegParser (992/1,464 branches) and the GUI, which was outside the collector scope.

- JSON replay used CsCheck with seed 0N0XIzNsQ0O2, 256 protection samples and 128 alias samples. An initial fixture omitted required lock offsets. Corrected the input and reran. A separate manifest test changes eleven properties independently. The audit also exercises a deliberately incorrect mask proof.
- The generated UART rejected 776 frames across 48 configurations, including narrow and 32-bit address limits. The checks require the correct response status, zero bus requests and unchanged register pins. This extends the 40-case order matrix with eight address-boundary cases. Simulation does not qualify physical serial devices.
- Python 3.13.15 with coverage.py 7.17.0 ran python -m coverage run --branch --source=runtime/python/regforge_hse -m unittest discover -s runtime/python/tests -v. Covered 979/1,239 lines and 277/414 branches. Seven directed faults were detected separately.
- Stryker.NET 5.2.0 used an isolated Release copy of RegForge.Hse and HseBoundaryTests. Built the reduced test project first to resolve System.IO.Ports. Ran dotnet stryker using scripts/stryker-hse.json narrowed by character offsets from the first frame-length comparison through the line before expectedCrc in RfgpProtocol.cs (lines 82–85). The first valid sample killed seven of fourteen, with four survivors and three uncovered. After checking both diagnostic lengths and truncation, fourteen of fourteen were killed. Report SHA-256 5E5DDAD7F1F720183D7DF4A3D95D4404659B220AC054E6657C2674923B1CDEC9. This is a bounded sample. Ignored and uncompilable changes outside the selected comparisons are excluded.

## Byte order across 40 configurations on 2026-12-14

RF-BUS-ORDER, RF-ORDER-INTERCHANGE and RF-ORDER-DRIVERS. Tested tree 87c7ef244a5fef0e1a2e5ce8fa3aaa144fb62361 before this entry. Windows .NET SDK 11.0.101, Release, with the external SystemRDL 1.33.0, OpenTitan regtool and SVD and IP-XACT schema checks enabled. Ran scripts/verify_all.ps1 on an isolated export of the staged sources and pinned dependencies. Its WSL C and C++ scripts use the development checkout. All eight gates passed, including 690 xUnit rows and 13 Python tests with no skips. External Cameo and SharpTestBench builds emitted warnings. StrictDoc 0.33.1 exported both documents. DocForge built 101 pages.

- Five data widths times two logical orders, two bus orders and two numbering conventions. See [byte lanes](lanes.md). The focused run passed 109 rows. SystemRDL exercises 32 supported tuples and eight required 24-bit rejections. Both new examples generated through the CLI with --emit all.
- Icarus and GHDL each exercised 2,288 strobed writes, including the empty set. A 24-bit wrong-strobe mutant failed in both. Icarus also exercised generated UART links. Compiled C, C++ and Rust tests observe raw memory and logical values separately. These are simulations and host checks, not target hardware qualification.
- Baseline from dotnet test tests/RegForge.Tests -c Release --no-build with Coverlet 10.1.1 via --test-adapter-path and --collect "XPlat Code Coverage" on the same compiled endian sources. The four-assembly filter matched RegForge.Core, RegForge.Hse, RegForge.Cameo and regforge. 18,883 of 20,660 lines and 12,008 of 15,800 branches covered. GUI, subprocesses, Python and HDL are outside this metric. The importer fuzz seed was 0N0XIzNsQ0O2.

## OpenTitan unknown resets and shadow recovery on 2026-12-14

Windows SDK 11.0.101, tree `c9f1a2a6e443ba4588fab2e99f6bbdce6fe7275b` before this entry. The first suite found two stale shadow outputs in GeneratorContractTests. Regenerating spacecraft_ctrl and startracker_g4 with the Release CLI and `--emit all` changed one write condition in each. With the upstream compiler, both schemas and regtool enabled, `./scripts/verify_all.ps1` passed all eight gates, 590 xUnit passes with zero skips, 13 Python passes and 240 directed TMR, parity and shadow checks. The solution build reported zero warnings and errors. StrictDoc 0.33.1 exported both documents and DocForge built 101 pages.

### G62 transaction comparison

Following the [shadow replay](shadow.md) with pinned OpenTitan 3310e7c and Verilator 5.020 on Ubuntu 24.04, the old primitive accepted a first write at step 4108 after the idle replica upset. The generator now inhibits writes while the storage error is asserted. The corrected simulation passed 4,114 cycles with seed `0x8dad734b`, 370 commits, 586 mismatched writes, 305 read cancellations, 300 staged idle holds and 265 reset cycles. A fault on the second write in the negative control failed at step 3. A fresh run in 929,948 bytes of NTFS scratch reproduced both results without the exFAT Make timestamp warning.

The comparison samples the update error relative to its transaction, before the edge for OpenTitan and after it for RegForge. It covers full-word 32-bit software RW, common reset, and idle replica corruption. It excludes simultaneous reads and writes, separate replica resets, hardware updates and whole-device behavior. The comparison runner and RTL were not instrumented for line coverage.

### G62 unknowns

With `regtool -j`, `-D` and `-r` on [the reset example](translate.md), the header words were 0xA0, 0x1200, 0, 0 and 0x35. Exchange replay retained eight unknown fields, including the five compact slots. The CLI refused conversion of this file to CSV under `--allow-loss` and preserved an existing destination. A separate copy passed 10/10 OpenTitanUnknownTests. Replacing the OpenTitan reader's unknown field assignment with numeric zero caused 9/10 to fail. This is one directed mutation. The seeded conversion suite ran with its default seed `0N0XIzNsQ0O2`. No new Stryker campaign ran.

Coverlet 10.1.1 passed 141/141 using `dotnet test tests/RegForge.Tests -c Release --no-restore -m:3 --filter "FullyQualifiedName~ExchangeTests|FullyQualifiedName~TranslationMatrixTests|FullyQualifiedName~DeepAuditTests|FullyQualifiedName~RdlGeometryTests|FullyQualifiedName~NativeRdlLocationTests|FullyQualifiedName~TranslationLocationTests|FullyQualifiedName~OpenTitan|FullyQualifiedName~InterchangeQualificationTests" --collect "XPlat Code Coverage"` with the test adapter path and Core filter. Counts include nested types and exclude external tools.

| Class | Lines | Branches |
|---|---|---|
| FieldDef | 36/44 | 16/44 |
| RegisterDef | 49/50 | 3/4 |
| TranslationRegistry | 120/136 | 151/169 |
| ReferenceInterchange | 289/298 | 303/350 |
| UtilityTranslators | 418/554 | 364/559 |
| OpenTitanResetWords | 50/50 | 48/48 |
| DesignRuleChecker | 101/459 | 106/328 |
| SemanticRegisterCheck | 92/97 | 69/78 |
| HardeningPrimitives | 81/263 | 9/38 |

## Register identity and write enables on 2026-12-14

Tested tree `d119fd1190b59f25bfd8bd3edc85ecca4bfa780c` before this entry, Windows SDK 11.0.101. With systemrdl-compiler 1.33.0, regtool 3310e7c and both XML schemas enabled, `./scripts/verify_all.ps1` passed all eight gates, 580 xUnit tests with zero skips and 13 Python tests. This included TranslationFuzzTests with default seed `0N0XIzNsQ0O2`. The solution built with zero warnings. A separate SharpTestBench build emitted 440 warnings. StrictDoc 0.33.1 exported both documents and DocForge built 101 pages.

- RF-EXCHANGE-RDL-GEOMETRY. At 98acb2f the external CLI placed MODE in bits 3 through 0 and FLAG at 31. The native path refused exchange due to missing bit order. Replaying [the numbering example](translate.md) now yields bits 31 through 28 and bit 0 from both readers. Tests checked all 32 single-bit positions, per-instance aliases, external storage, mixed-order rejection and one-based native source positions after flattening.
- RF-EXCHANGE-REGWEN. The CLI recovered PORT_REGWEN_1 for PORT_1. The upstream RTL gate assignments match both enables. Invalid bindings, disabled software controls and missing hardware gates fail before publication. This is a comparison of RTL connections. No full OpenTitan transaction equivalence or unknown-reset support is claimed.
- Coverlet 10.1.1 passed 61/61 using `dotnet test tests/RegForge.Tests -c Release --no-restore -m:3 --filter "FullyQualifiedName~RdlGeometryTests|FullyQualifiedName~NativeRdlLocationTests|FullyQualifiedName~TranslationLocationTests|FullyQualifiedName~OpenTitan|FullyQualifiedName~InterchangeQualificationTests" --collect "XPlat Code Coverage"` with the collector adapter path and Core filter. Including nested types, ReferenceInterchange reached 278/295 lines and 269/332 branches, TranslationRegistry 107/127 and 128/147, SpecImporters 428/608 and 421/966. The external compiler and regtool are outside Coverlet.
- An isolated Release replay of RdlGeometryTests, NativeRdlLocationTests and OpenTitanRegwenTests passed 25/25. In a copy of Core, reversing the elaborated-index branch, adding one to source columns, removing indexed-enable validation and applying the package guard only to device trees caused 19 failures and six passes. The four changes were injected together. This is a directed fault check without an individual Stryker score.

## Packing, RAL and mutation follow-up on 2026-12-14

Windows tree `c21daa600a34b981b995b56e80e16ad7ed49b1b8` before this entry. SDK 11.0.101 passed `./scripts/verify_all.ps1` across eight gates with 555 xUnit passes, zero skips and 13 Python passes. StrictDoc 0.33.1 exported both documents and DocForge built 101 pages.

- G87. PackingDomainTests now checks the exact oracle census in [the proof scope](proofs.md). Feasibility and the optimum including split cost agree for all 1,580 inventories. Exhaustion of 5,496,552 placements covers all labeled assignments in that finite model. It cannot prove unrestricted search correctness.
- G93. Following [the XSim recipe](out-uvm.md), `dotnet run --file scripts/CheckUvmXsim.cs -- $cli $out $vivado` passed using Vivado 2026.1 BASIC and UVM 1.2. Each rack GAIN field saw four reads and two writes. Both zero/nonzero by read/write crosses measured 100% with live covergroups. Four UVM/RSRC/NOREGEX warnings concerned dotted resource names. Zero errors and fatals in the normal run. SHA-256 of normal xsim.covinfo was `0787767e019b2d723d46eb79ff216901f686de83677bc96a3398e3ccffcfbab3`. RF_INJECT flipped bit zero at 0x1304 and produced UVM_FATAL RF_READBACK at the reset check without a pass marker. No Questa, standalone XCRG report or RTL line coverage was measured.
- Coverlet 10.1.1 using `dotnet test tests/RegForge.Tests -c Release --no-build --filter "FullyQualifiedName~PackingDomainTests|FullyQualifiedName~SocUvmTests" --collect "XPlat Code Coverage"` passed 3/3. NativeSolver including nested types reached 131/139 lines and 187/226 branches. SocUvm reached 53/54 and 23/26. This excludes the standalone XSim runner.
- G95. The repeat below supersedes the initial sample for the same 16 edits. The original results remain for comparison.

## Upstream reset and hardening regressions on 2026-12-14

Tree `6e81bc0a963a56ebfd49140106b74f19a7b53c74` before this entry. Windows .NET SDK 11.0.101 passed all eight gates of `./scripts/verify_all.ps1` with 555 xUnit passes, zero skips and 13 Python passes. StrictDoc 0.33.1 exported both requirements documents and DocForge built 101 pages.

- G53. systemrdl-compiler 1.33.0 rejected register-level paritycheck in both original examples. The revised SPI and sensor inputs and an emitted odd-parity variant elaborated with the declared register property. Restoring the invalid property failed. The native round trip covers each hardening enum. This verifies metadata, not external implementations of hardening or complete language conformance.
- G62. regtool 3310e7c reproduced the template-only mismatch for indexed_reset.hjson. The physical C defines gave word resets 2, 3, 0x201c1814 and 0x24. The full importer now recovers all four and rejects malformed or inconsistent definitions. Standalone reggen-json cannot reconstruct per-instance expressions from a template. Indexed REGWEN, unknown reset bits and full shadow behavior remain outside this evidence.
- With both external tools enabled, `dotnet test tests/RegForge.Tests -c Release --filter "FullyQualifiedName~OpenTitan|FullyQualifiedName~InterchangeQualificationTests" --collect "XPlat Code Coverage"` using Coverlet 10.1.1 passed 27/27. Covered lines and branches including nested types were OpenTitanResetWords 44/44 and 40/40, ReferenceInterchange 235/254 and 199/268, SpecImporters 265/582 and 255/958, UtilityTranslators 397/541 and 328/549. Eleven malformed header controls supplement the existing fuzz suite. No new Stryker score for these paths.

## Interchange follow-up on 2026-12-14

Tree `bc628adbcaee8b113a89761a2dc1fa37c9c73c4b` before this entry. On Windows, .NET SDK 11.0.101, `./scripts/verify_all.ps1` passed eight gates with 540 xUnit passes, zero skips and 13 Python passes. The separate SharpTestBench build reported 440 warnings. StrictDoc 0.33.1 exported both requirements documents and DocForge built 101 pages.

With systemrdl-compiler 1.33.0 and regtool 3310e7c enabled, TranslationMatrixTests exercised 25 readers directly against 18 writers and two external fixtures via validated exchange against those writers. Checks cover reset, access, masks, offsets, packaging declarations, explicit rejections and invalid input. A 64-bit XLSX case exposed silent truncation risks in two 32-bit profiles. G64 covers the registry with finite fixtures. G63 now locates typed properties and included RDL sources. Generated regtool JSON and some legacy readers still lack original property coordinates.

Coverlet 10.1.1 with `dotnet test tests/RegForge.Tests -c Release --no-build --collect "XPlat Code Coverage"` using the adapter path and the union of TranslationLocationTests, TranslationMatrixTests, OpenTitanInterchangeTests, InterchangeQualificationTests and ExchangeTests passed 71/71. Covered lines and branches including nested types were PlatformExports 119/127 and 70/92, ReferenceInterchange 231/242 and 208/260, TranslationRegistry 105/121 and 121/137, JsonLocations 44/44 and 27/34, SpecImporters 374/574 and 392/948, UtilityTranslators 391/528 and 341/542. No new Stryker campaign for these readers.

G68 followed the translation chapter's catalog probe on Vivado 2026.1 BASIC, part xc7a12ticsg325-1L. All 28 ports, 19 AXI mappings, clock and reset passed. A second project discovered `regforge.local:user:channels_axi4_lite:1.0` and generated IP targets. A probe expecting 16-bit WDATA failed at the width check. Clock frequency and documentation advisories require integrator review. No implementation timing, place and route or Platform Designer result.

## G83–G99 • integrated verification

Windows .NET SDK 11.0.101, tested tree `c0778d69af6ddef6d81f2ce2764372c8ee9da8c9` before this entry. All eight gates of `./scripts/verify_all.ps1` passed with DOTNET_PROCESSOR_COUNT=2, the real SystemRDL compiler and OpenTitan regtool, both XML schema sets and smoke.hjson enabled. Release xUnit passed 526, failed zero and skipped zero. The Python suite passed 13. The solution build had zero warnings. The separate SharpTestBench build reported 440 warnings. CheckSoc passed all five consumer languages, preserved all 27 BOARD files on replay and completed DUAL with 143 transfers and one cancellation. StrictDoc exported both documents. DocForge rebuilt 101 pages. See [the proof assumptions](proofs.md), [artifact reconstruction](packing.md) and the component campaigns below.

- The integrated run used `dafny run --target cs --verbose --cores 1 --solver-path <z3> Allocation.dfy` in a fresh results directory. Dafny 4.11.0 reported 19 verified obligations and zero errors. Z3 4.15.5 answered three unsatisfiable interval negations plus four models, and three unsatisfiable group negations plus six models. The compiled reference exercised eight rows. These mathematical obligations do not prove the unrestricted C# search.
- After a Release build, `dotnet run --no-build --project tests/RegForge.Proofs -c Release -- --system <results>` checked the generated BOARD fabric SHA-256 `4A07AF4F4DEB4F51F996204CE44DC7A965D0F33934E77346294B93CD0F3A389E` and coherent block `E14E4C4C89E6A8894DED35B0EBF0F6DEE905F9ED565DB8E90E5E3AFC0D8623DC`. Both healthy transition monitors passed. Yosys produced counterexamples for decode, offset, miss, early publication, torn capture, reset and cancellation faults.
- The isolated G84–89 suite passed 46/46 across artifact guards, all 38 output flags, finite packing, wide sequences, networking and host-client checks. Coverlet measured 461/469 executable lines and 333/411 branches in five Artifact files, and 131/139 lines and 187/226 branches in NativeSolver. Coverage excludes proof tools and generated hardware.
- The placement oracle exhaustively scored 5,496,552 labeled placements for 1,580 three-field inventories in the documented finite domain. It classified 286 inventories as infeasible. For reproduction use `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~PackingDomainTests --logger "console;verbosity=detailed"`. The [system gate](proofs.md) includes this check.
- At the initial milestone, unrestricted packing correctness, behavioral replay for wrapper languages, UVM execution and a clean Stryker rerun remained open. See the subsequent XSim and mutation results. The bounded replay of surviving and timed-out mutations below does not change the original Stryker score.

## Qualification G94 through G96

RF-QUAL-TREE, RF-QUAL-MUTATION and RF-QUAL-FUZZ are Draft. The integrated Windows build used the corrected sequence selector, the supplemental translation changes and the system HDL checks. SDK 11.0.101 rebuilt Core, Cameo, CLI and Tests in order with `dotnet build <project> -c Release -m:1 --no-restore -p:BuildProjectReferences=false` after restore. Unchanged external dependencies were reused.

- Run the Coverlet command under hierarchical composition with `--no-build`, `-m:1`, the campaign settings below and filter `FullyQualifiedName~HierarchyStressTests|FullyQualifiedName~TranslationFuzzTests|FullyQualifiedName~CriticalGeneratorTests`. The first integrated run passed 51, failed zero and skipped the OpenTitan opt-in test. Coverlet 10.1.1 measured 5,634/19,122 lines and 3,744/14,172 branches across the four production assemblies. The ten generator subjects accounted for 2,061/5,568 lines and 890/2,445 branches. These figures exclude scripts and any later separate external-tool run.
- G94 used seed 940617 and 16 racks. All 1,024 leaf placements and 8,192 words agreed with the oracle. Both malformed placement controls were rejected. Windows layout.json SHA-256 was `c4b723c21a76cebf5406eb963c39bb1d8d60bbca17f58da37c85e930c5258227`.
- G96 exercised all 27 input IDs and 18 output IDs with CsCheck seed `0N0XIzNsQ0O2` and 128 iterations, with the process limits below. SystemRDL compiler 1.33.0 ran eight prefix mutations plus positive and empty controls. The two vendor packaging recipes ran three samples each, without running vendor tools. No shrunk counterexample was reported.
- G96 reran `RegForge.Tests.TranslationFuzzTests.UpstreamOpenTitanCorpus` alone with the existing OpenTitan regtool launcher at revision 3310e7c95d00 and a valid smoke fixture, SHA-256 `ee49db17d9b686e36380895a08ac0507a2733e0b8ea434db7df76b14fe9210ef`. The clean Core and test binaries ran in an isolated copy via `dotnet vstest RegForge.Tests.dll --Tests:RegForge.Tests.TranslationFuzzTests.UpstreamOpenTitanCorpus`. The rerun passed, giving a passing result for all 52 distinct tests across the two runs. Eight truncated inputs per external tool exercised the boundary. No individual process transcript is asserted for those prefixes.

### G95 bounded mutation evidence

The first sample used Stryker.NET 5.2.0, Release, one worker, the `CriticalGeneratorTests` filter and the ten source spans in `scripts/mutate_critical.ps1`. The four baseline tests passed after correcting PowerShell argument expansion. Build analysis retried with .NET 11 explicitly selected. Stryker created 32,875 mutations across Core, marked 1,683 as compile errors and ignored 31,176 by source selection. The latter counts include files outside the sample. Of the 16 selected mutations, nine were killed, two survived, five timed out and zero lacked coverage. The script failed its detection gate. Timeouts are inconclusive.

| Production file | Killed | Survived | Timeout | Ignored | Compile error |
|---|---:|---:|---:|---:|---:|
| VerilogGenerator.cs | 0 | 0 | 1 | 3372 | 39 |
| VhdlGenerator.cs | 1 | 0 | 0 | 895 | 37 |
| BusAdaptersGenerator.cs | 0 | 0 | 1 | 1360 | 5 |
| SocFabric.cs | 0 | 0 | 1 | 115 | 0 |
| SocModules.cs | 0 | 0 | 1 | 162 | 14 |
| CHeaderGenerator.cs | 3 | 0 | 0 | 161 | 7 |
| CppHeaderGenerator.cs | 1 | 2 | 0 | 1735 | 30 |
| RegMapJsonGenerator.cs | 0 | 0 | 1 | 56 | 2 |
| FormalContractGenerator.cs | 3 | 0 | 0 | 595 | 6 |
| TestbenchGenerator.cs | 1 | 0 | 0 | 2450 | 22 |

The JSON report SHA-256 was `d8d5345d22737fb7493dc927028718661ea99e927356c72f0fbd080d6c8f801e`. The initial script baseline invocation split a PowerShell argument into single characters. Keeping the argument list as an array fixed it before Stryker started. The original C++ mask assertion matched the first eight hex digits of a 64-bit mask. Mutations 19950 and 19951 replaced the left shift with signed and unsigned right shifts. The corrected assertion requires the complete `0xFFFFFFFFU;` literal. The corrected baseline passed 4/4. The sample now adds 180 seconds to Stryker's per-test timeout estimate for launch and RTL audit latency, and prints all component summaries before enforcing the gate. The original hardware audit timeouts remain unchanged. The repeat below uses the same mutation sample.

A separate xUnit run compiled the seven unresolved source edits behind mutually exclusive switches in a disposable Core build. It used the revised CriticalGeneratorTests, one switch at a time, with four unmodified controls. All 11 checks passed. These are directed detections and do not change the Stryker counts.

| Mutation ID | Replayed edit | Observed detection |
|---|---|---|
| 1248 | Replace stride minus one with stride plus one | AUD105 simulation reported stall or decode. |
| 1976 | Remove the module name suffix | AUD105 reported incorrect RTL specialization for FAST. |
| 7799 | Increase the AXI byte-strobe upper bound by two | Expected `[3:0] s_axi_wstrb` missing. |
| 15315 | Increase the native address upper bound by two | Expected `[7:0] req_addr` missing. |
| 19950 and 19951 | Replace `1UL << block.DataWidth` with `>>` and `>>>` respectively | Full mask literal missing in each case. |
| 22662 | Replace the register schema identifier with an empty string | Expected `regforge.regmap.v1`, received an empty string. |

The directed TRX SHA-256 was `f685c93defbf693847c7e3adee68fa0e4e7b30a544e6988d207ecf35f3a87ec8`. The final 11-file qualification source manifest SHA-256 was `760d80e51983aabd7c6388b86a5d1f9591917f331895f3773f4036ec75c0304f`. It lists the six profiles, PowerShell runner and four affected C# tests in ordinal repo-relative path order. Each UTF-8 row contains the lowercase SHA-256 of the file bytes, two spaces, the slash-separated path and CRLF. StrictDoc exported both documents under Ubuntu 24.04 after replacing an unescaped wildcard in a requirement comment.

### G95 repeat on 2026-12-14

The corrected sample passed with exit code 0 in the isolated Windows qualification snapshot using .NET SDK 11.0.101 and Stryker.NET 5.2.0. The 11-file source manifest above was verified before launch. After the Release build, the command was `./scripts/mutate_critical.ps1 -Profile sample -Results $out -NoBuild` with `DOTNET_PROCESSOR_COUNT=1`, an existing unique results directory and one mutation worker. The Release baseline passed 4/4. Stryker's additional timeout was 180000 ms. Hardware audit deadlines were unchanged.

All 16 selected edits matched the initial run by file, source span and replacement. Stryker reported 16 killed, zero surviving, zero timed out and zero uncovered. This included both previous C++ mask survivors and all five previous timeouts. CHeaderGenerator, CppHeaderGenerator and FormalContractGenerator each accounted for three kills. SocFabric, SocModules, BusAdaptersGenerator, TestbenchGenerator, VerilogGenerator, VhdlGenerator and RegMapJsonGenerator each accounted for one. The 100% score applies only to this bounded sample. Of 32,875 mutants created, 31,176 were filtered out and 1,683 were excluded with CompileError. Full component campaigns and fresh coverage collection were outside the repeat.

| Repeat artifact | SHA-256 |
|---|---|
| subjects.json, identical for both runs | `772592d8789054766dae9c9c7f17486e754eb468e4a57d9f5335832b545fc50a` |
| stryker-sample.json | `80d80535dcf59cc1d70ff57576cf32937f7751925f7be30d9e4094b3bddbfaa0` |
| baseline.trx | `19a7ef2035775b2f829e75f8e4b88d782bc5562e57537a6a8c2bacc7ee083d07` |
| reports/mutation-report.json | `2f38c04bd042340192879cbacb0e054ff016d193b051cf083edbde4fd5416584` |

## Replaying seeded hierarchy and conversion campaigns

G94 exercises the real Cameo-Reg parser, leaf compiler, layout planner and hierarchy audit. The project contains four reusable leaf files with eight words each, sparse page maps and one reserved page per tile. Each rack has eight tiles with eight channels each. The independent oracle checks every instance name, physical byte address, size, word offset and reset. The same project runs with worker limits of one and four. In the 16-rack run with seed 940617, rack R0 placed tile T0 at byte offset 720896. That tile placed C0 at 32768. Adding the system origin of 1073741824 gives 1074495488, the value to check at R0.T0.C0 in layout.json. A relocated final window must fail audit and frozen replay. The default two racks give 128 leaves. Use 128 racks for 8,192 leaves and 65,536 word instances. Planning excludes full-system RTL generation, simulation and place-and-route.

Start at the checkout root in PowerShell 7 with an existing artifact directory. A fresh child holds the generated example, layout lock and test report. Omit REGFORGE_TREE_OUT for automatic cleanup.

```powershell
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Start at checkout root' }
$base = $env:CODEX_ARTIFACT_ROOT
if (!$base -or !(Test-Path -LiteralPath $base -PathType Container)) { throw 'Set CODEX_ARTIFACT_ROOT' }
$run = Join-Path $base ("RegForge-campaign-" + [Guid]::NewGuid().ToString('N'))
if (!(Test-Path -LiteralPath $run -PathType Container)) { New-Item -ItemType Directory -Path $run | Out-Null }
if (!(Test-Path -LiteralPath $run -PathType Container)) { throw $run }
$env:REGFORGE_TREE_OUT = $run
$env:REGFORGE_TREE_SEED = '940617'
$env:REGFORGE_TREE_RACKS = '16'
$env:REGFORGE_FUZZ_SEED = '0N0XIzNsQ0O2'
$env:REGFORGE_FUZZ_ITERATIONS = '128'
dotnet test tests/RegForge.Tests/RegForge.Tests.csproj -c Release --filter 'FullyQualifiedName~HierarchyStressTests|FullyQualifiedName~TranslationFuzzTests' --results-directory $run --logger 'trx;LogFileName=campaign.trx'
if ($LASTEXITCODE) { throw 'Review campaign.trx' }
```

G96 discovers all standard importer and exporter identifiers, including aliases, through the same registry as translation. Each native reader starts with a valid document and an empty negative control. CsCheck 5.0.2 supplies reproducible edits and shrinks failing coordinates. Workbook mutations truncate the ZIP stream. A strict success must round-trip through exchange JSON. Each writer sees generated field widths and resets. Tests check decoded geometry and reset, platform declarations or the explicit loss ledger. To reproduce a minimized case, replace REGFORGE_FUZZ_SEED with the seed from the failure and select the same test. Retain the TRX, input fixture, minimized coordinates, repository revision and SDK version. The default is 24 iterations per identifier. Vivado and Platform Designer recipes invoke the mandatory AXI RTL audit and cap each writer at three samples. Ensure the HDL audit tools, including Icarus Verilog, are on PATH. These are bounded functional checks.

The external adapters reject input without a tool. Their extra process-based tests remain skipped until supplied with REGFORGE_RDL_PYTHON for systemrdl-compiler 1.33.0 or both REGFORGE_REGTOOL and REGFORGE_REGTOOL_INPUT for a supported OpenTitan block. Provide absolute executable and input paths. These campaigns cap external samples at eight per tool, plus controls. Running native cases alone gives no evidence for external compilers or vendor tools.

### Mutating critical generators

G95 uses Stryker.NET 5.2.0 with six full profiles and one bounded sample covering the actual Core sources and regular test assembly. From the same checkout and PowerShell session run an inventory, then select a profile.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Start at checkout root' }
if (!(Test-Path -LiteralPath $run -PathType Container)) { throw 'Create the campaign directory above' }
./scripts/mutate_critical.ps1 -Profile all -Plan
./scripts/mutate_critical.ps1 -Profile sample -Results $run
```

The sample selects one production expression in each of ten files. It derives [Stryker character spans](https://stryker-mutator.io/docs/stryker-net/configuration/) from unique source text on the current checkout. A missing or ambiguous anchor requires review. The four CriticalGeneratorTests check the GPIO control bus widths, host masks, register schema, testbench addresses, formal properties, fabric alignment and mapped module names. Use `-NoBuild` only when a current Release test build exists. It skips the baseline rebuild. Stryker still performs its own build.

The full profiles are `verilog`, `vhdl`, `bus`, `software`, `soc` and `verification`. Choose `all` to run them serially. Plan mode verifies source selectors and hashes only. Run mutation separately from builds and tests in this checkout, monitor Stryker and VSTest workers for runaway processes and record any interruption. Each run retains the configuration, subject hashes, baseline TRX, log and JSON report in a new directory. Build intermediates follow the project's normal paths. The script requires a passing baseline and a detected mutation in each selected file. Review surviving, uncovered, timed-out and excluded mutations separately. A completed script does not establish that every mutation was killed. Retain line and branch coverage separately using the coverage workflow on this page.

## HDL verification G90 through G93, G97 and G99

RF-SOC-PROTOCOL, RF-HDL-REPLAY, RF-SOC-RAL, RF-RAL-RUN, RF-HDL-QOR and RF-HDL-CONSUMERS are Draft. The [hardware checks](https://github.com/jeffadickson/RegForge/blob/main/docs/HDL_CHECKS.md) and [UVM chapter](out-uvm.md) describe the supported profiles and commands.

- Windows SDK 11.0.101, isolated section 4 snapshot with the supplemental changes. The SHA-256 of its 22-file source manifest was `6ac9fe5c9f3efa4e7f64c30538d09f70c1e2a59cd2809f9e4857cc2dee3101d1`. Use the section 4 manifest convention on the seven changed production files, two scripts, three UVM example files and ten test files. The build restored the project graph, reused unchanged section 4 dependencies and rebuilt Core and Tests with `dotnet build <project> -c Release -m:1 --no-restore -p:BuildProjectReferences=false`. Tests and the isolated Release CLI both used the new Core assembly.
- Use the Coverlet 10.1.1 command under hierarchical composition with `--no-build`, `-m:1` and filter `FullyQualifiedName~SocNetworkTests|FullyQualifiedName~SocUvmTests|FullyQualifiedName~HdlBindingTests`. All 15 passed. The seven changed production files covered 849/1,053 lines and 334/567 branches, including 102/103 lines and 31/34 branches in NetworkAssertions and SocUvm. The four-assembly filtered totals were 4,067/18,064 lines and 2,192/12,991 branches. Script and HDL coverage were not measured.
- G90. Icarus 14.0 build 8b25229ed checked the native bus with contention seed `0x534F4334`, delayed replies and reset. Each of the five front ends passed with both synthetic leaves and a complete generated system. The native port and five front ends rejected six injected traces. The shared native network carried the concurrent traffic. Each protocol driver exercised one active master.
- G91. Fresh SystemVerilog and VHDL replay used the RTL and F# generation steps in `scripts/check_conformance.ps1` followed by `bash tests/conformance/replay.sh <results>` in Ubuntu 24.04. Icarus 12.0 and GHDL 4.1.0 each passed GPIO 8,197 rows with seed 31831, SpaceWire 8,215 rows with seed 74129 and masked events 1,025 rows. Both backends rejected a dropped-ready mutation on row 1. Four wrapper interfaces passed the C# binding check only. No Scala, Amaranth or Clash elaboration was measured.
- G92 and G93. The rack example produced two leaf packages, nested maps, two memories and one root lock. Changing the second child offset after audit prevented publication. The C# runner compiled with `dotnet build scripts/CheckUvm.cs -c Release` after removing the unsupported file-based build argument `-m:1`. **Initial Questa attempt only.** The subsequent XSim gate is documented above. No configured Questa toolchain or Accellera UVM source tree was available. This initial attempt produced no simulator result.
- G97 and G99. Fresh GPIO output passed the pinned Slang 12.1.0+42710c788 and Yosys 9e75a4385 comparisons. The modified RTL produced exactly the two address-port mismatches and one evaluated address-constant mismatch. nextpnr-ice40 0.11.1-144-g2b232794, seed 9701, reported 232 cells and 188.822 MHz against 359 cells and 48.149 MHz for the injected accumulator. Both regression checks tripped. These are placement estimates for one HX8K CT256 fixture. A modified pin assignment file was rejected before synthesis.
- StrictDoc exported compiler.sdoc and review.sdoc under Ubuntu 24.04 with `--formats html --no-parallelization`. No new Stryker run or full repository regression was part of this isolated run.

## G69–G82 • host clients, Windows explorer and editor automation

Windows SDK 11.0.101. The integrated implementation in tree `d4df921e9a9067e65818b0aea9dc7760826cbe41` passed all eight gates of `./scripts/verify_all.ps1`, with 458 xUnit passes, five opt-in skips and 13 Python passes. All 57 tests in ExchangeTests, InterchangeQualificationTests and OpenTitanInterchangeTests subsequently passed with both schemas, regtool and the SystemRDL compiler enabled.

- Tree `e3494d74ba8efc8a4fb6918679158f439c3a111f` adds strengthened consumer and protocol assertions and manual clarifications. The CheckSoc command in the [system guide](soc.md) passed twice. Its final run exercised driver codes 21–24 in C99, C++, C#, Rust and Python. BOARD retained all 26 files on replay. DUAL completed 143 requests and cancelled one on reset. BENCH exercised six endpoints. All four [JSON lines](https://github.com/jeffadickson/RegForge/blob/main/examples/hierarchy/explorer.jsonl) returned success through the CLI.
- `dotnet test tests/RegForge.Tests -c Release --no-build --filter "FullyQualifiedName~CommandServiceTests|FullyQualifiedName~LanguageServerTests|FullyQualifiedName~SystemExplorerTests" --collect "XPlat Code Coverage"` passed 10/10. Coverlet 10.1.1 measured 73/100 line entries and 28/62 branches for CommandService including generated state machines, 101/112 and 96/128 for LanguageServer, and 67/474 and 21/483 for Program. The isolated host suite passed 28/28, with 591/621 lines and 582/784 branches across SocBindings, SocHostIndex, BindingAudit, SocHostAudit, SocClient and SystemExplorer before the replay-order correction.
- Windows screenshots at 96 DPI and larger simulated fonts exposed selection and scaling faults, corrected before integration. Windows loopback exercised failed reconnection and recovery. Physical hardware, native 150 percent DPI and GUI and Python line coverage remain unmeasured. Negative tests include corrupt maps, malformed frames, cancellation, interrupted writes and injected FIFO errors. No separate Stryker or generalized input fuzz campaign ran on the Windows GUI or protocol servers.

## G53–G68 • interchange profiles and independent consumers

Windows SDK 11.0.101. The first integrated tree `96365b29b763dece0464a5511ec836aa7e5ec6fb` passed 450 .NET tests before the final OpenTitan adapter changes. Final evidence for `b0303f49ce967eb3cf7c559123cfa1d9884a6ac3` (before this entry) follows.

- All eight gates of `./scripts/verify_all.ps1` ran before commit, with 450 xUnit and 13 Python tests passing on the pre-OpenTitan build. After integrating the adapter changes, the Core, Cameo, CLI and Tests projects rebuilt. The final `dotnet test tests/RegForge.Tests -c Release --no-build --filter "FullyQualifiedName~ExchangeTests|FullyQualifiedName~InterchangeQualificationTests|FullyQualifiedName~OpenTitanInterchangeTests|FullyQualifiedName~TranslationAccessTests"` passed 75/75 with no skips. REGFORGE_RDL_PYTHON, REGFORGE_REGTOOL, REGFORGE_IPXACT_XSD and REGFORGE_SVD_XSD were set. StrictDoc exported both documents and DocForge rebuilt 101 pages. See [qualification commands](https://github.com/jeffadickson/RegForge/blob/main/examples/interchange/qualification.md) and [the translation guide](translate.md) for external options, independent expected values and profile restrictions.
- The isolated qualification suite passed 73/73 including both schema gates and the systemrdl-compiler 1.33.0 bridge. Coverlet 10.1.1 reported 3,711/18,515 lines and 2,927/13,917 branches in four assemblies. TranslationRegistry measured 85.84/87.59 percent line/branch, RegisterRows 91.66/72.85, RegisterXml 89.92/71.86, PlatformExports 90.19/69.76 and CLI TranslateCommand 48.05/29.80. Independent checks used PeakRDL-IPXACT 3.5.0, a separate .NET extension host, dtc 1.7.0 and fdtget. The overlapping-block mutation was rejected.
- Following the real regtool run, the isolated focused suite passed 24/24. OpenTitan importer method coverage was 93.40 percent lines, 75.42 percent branches. The ReferenceInterchange class measured 89.32/71.05 percent. The twelve header offsets include one window, plus eleven modeled registers with matching resets. The upstream RTL generator ran on Windows. JSON and C headers agreed across Windows and Ubuntu after line-ending normalization. See the [upstream revision](https://github.com/lowRISC/opentitan/tree/3310e7c95d005a0ef5b6e8a1576e52daae6b083a). No external program is instrumented by these coverage figures.
- Unverified or incomplete areas include unrestricted SystemRDL elaboration, unknown resets and indexed REGWEN behavior, full source locations across every importer, all pairwise translation directions and vendor acceptance in Vivado or Platform Designer. The tests include malformed inputs and seeded round trips. No section-specific Stryker campaign ran.

## System interconnect G39 through G48 and G50 through G52

Integrated tree `87b305363094a3442a31b7feb178ad9499a9b12f` passed all eight gates of `./scripts/verify_all.ps1` with DOTNET_PROCESSOR_COUNT=2. Release xUnit passed 395 with no skips or failures. Python passed 13. StrictDoc exported both requirements files. DocForge built 101 pages.

RF-SOC-NETWORK, RF-SOC-TRANSFER and RF-SOC-SERVICE remain Draft. G49 uses the separate [AXI4 Full checks](out-axi4.md). Windows Release, .NET SDK 11.0.101, Icarus 14.0 development build 8b25229ed and Yosys 0.71+164 9e75a4385. The [network guide](https://github.com/jeffadickson/RegForge/blob/main/docs/SYSTEM_NETWORK.md) gives the workload, signal contract and results.

- The isolated integration snapshot used the section 3 model and the section 4 network sources. The SHA-256 of the sorted source manifest was `4989266b8a0c12d932165a61e5314dd50874f2557ea00b5810e27c2655cad0a7`. To reproduce the manifest, list the seven changed production C# files, SocNetworkTests.cs, the two network RTL drivers and five files under examples/network. Sort by repo-relative path using ordinal comparison. Each UTF-8 line contains a lowercase SHA-256 of file bytes, two spaces, the slash-separated path and CRLF.
- `dotnet build tests/RegForge.Tests -c Release -m:1` succeeded with five XML documentation warnings in the external Cameo dependency. Run the Coverlet command under hierarchical composition with filter `FullyQualifiedName~SocNetworkTests`, `--no-build` and `-m:1`. All 13 passed with none skipped. The suite compared both front ends, rejected eight malformed configurations and checked lock drift.
- Coverlet 10.1.1 reported 725/781 lines and 275/408 branches across the seven changed production files. The four new files NetworkRtl, NetworkBridges, NetworkProbe and SocNetwork accounted for 429/434 lines and 141/160 branches. The filtered run across all four instrumented assemblies covered 3,210/17,938 lines and 1,714/12,928 branches. These are C# measurements only.
- Four Icarus contention runs with xorshift32 seed `0x534F4334` completed 192 transfers each, with 385, 386 and 388 clocks for round robin at 0, 1 and 3 stages and 386 clocks for fixed at 1 stage. AXI4-Lite, APB4, Wishbone Classic, AHB-Lite and Avalon-MM each replayed the same transactions against a delayed reference model and the complete generated top. The latter also checked byte-strobe gating and exactly one write-one pulse. These traces cover selected profiles. They do not establish protocol compliance or hardware timing.
- Run `regforge soc examples/network/bench.soc.rfg --views examples/network/bench.views.rfg --jobs 1 -o build/bench --freeze-layout build/bench.lock.json`. Repeat with `--views examples/network/bench.views.cameo --locked-layout build/bench.lock.json` and a separate output directory, omitting the freeze option. Both runs produced 30 matching artifacts, including network RTL SHA-256 `59cea9dee5db5f234006b785c9c6911e5c365365fb7f678f1156cee42773db72`. The separate audit records include varying elapsed times.
- Six independent edits to copies of `soc/bench_network.sv` compiled and each triggered a fatal failure. Set the retiring tag to zero, disable orphan quarantine, force the 32-bit lane shift to zero, allow writes on DMA's read-only route, retire without waiting for take, or reset the next grant index to zero. For each run `iverilog -g2012 -s network_test -o fault.vvp fault.sv tests/rtl_verify/network_test.sv` and `vvp fault.vvp`. These directed HDL faults are separate from Stryker. No new Stryker campaign ran for this slice.
- StrictDoc exported both compiler and review documents with `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$out" --no-parallelization` under Ubuntu 24.04.

## G26–G38 • coherent words, placement and register views

Windows with .NET SDK 11.0.101. Source and regenerated examples at tree `0f8c1b59e51a25974f3baf3046c2898daeec219b` before this evidence entry. The final packing guide clarification followed test startup.

- `./scripts/verify_all.ps1` with DOTNET_PROCESSOR_COUNT=2. All eight gates passed with 382 xUnit tests, no skips or failures, and 13 Python tests. First run found a JSON-only selection regression and a Yosys timeout. The next run caught the missing RF-EMIT-SEQUENCES contract. CLI smoke checks on examples/coherent/wide.rfg produced only the manifest with `--emit json` and only the two callbacks with `--emit sequences`, each alongside its audit record.
- The isolated integration build ran 59 tests in WideSequenceTests, PhysicalPackingTests, RegisterConditionTests, AliasViewTests, IndexedAccessTests, RegisterViewRtlTests and AxiBurstWidthTests with `dotnet test -c Release --collect "XPlat Code Coverage"`. Before the selector correction, Coverlet measured 4,213/17,458 lines and 3,214/12,738 branches across four assemblies. Selected line/branch percentages were WideRegisters 94.04/77.56, SequenceRtl 100/98.61, SequenceApi 100/94, PhysicalPacking 96.15/76.92, PhysicalAudit 100/58.33, PackingRevision 82.22/58.69, PackingCost 23.84/38.19 and RegisterViews 100/85.09. Emitted code was not instrumented.
- Wide reset seed 261031, physical grid seed 54235. Checks include 48 small independent placement grids, reserved selectors, malformed groups and contradictory aliases. Both coherent probes passed in Icarus and GHDL. Exposing staged data before commit was detected by the probe. The Python alias and indexed suites passed on the regenerated inputs. No section-wide Stryker campaign or unrestricted grammar fuzzing.
- The [measurement example](packing.md) used iCE40 HX8K CT256, auto pins and a 25 MHz request. Sixty-four common transfers produced 273/278 request transitions. Candidates A/B each used 49 logic cells, with 9.468/9.482 ns routing contribution and estimated Fmax 278.16/222.32 MHz. The routing objective picked A. These are tool estimates for the two candidates. No board measurement or global optimum is implied.

## G11–G25 • subsystem composition and reuse

Windows, .NET SDK 11.0.101, test tree `0c6b015ab598461d3f470b0c2d231111b08bdbbd` before this evidence entry.

- `./scripts/verify_all.ps1` passed all eight gates with DOTNET_PROCESSOR_COUNT=2. Release xUnit passed 330, failed 0, skipped 0. The initial run with four processors reported two AUD104 Yosys timeouts (328 passed). The retry kept the same tool timeouts and mandatory audit.
- `dotnet test tests/RegForge.Tests -c Release --no-build --filter "FullyQualifiedName~Soc|FullyQualifiedName~SystemDiff" --collect "XPlat Code Coverage"` with Coverlet collector 10.1.1 and the Core, Cameo and regforge assemblies passed 80/80. Seeds 70311 and 54219 cover independent array arithmetic and small layout enumeration. Negative tests exercise array overflow, malformed views, corrupt cache data and ten package faults.
- Selected line/branch percentages were SocPlanner 93.33/76.15, SocAddressViews 94.50/82.35, SocTop 98.19/91.07, SocBusCrossing 96.22/71.42, SocDependencies 98.90/88, SocPackages 91.25/75 and SystemDiff 94.59/73.61. Coverage predates the CLI help edit and final interrupt probe. It excludes generated RTL and host consumers.
- The CheckSoc command on the [system guide](soc.md) compiled the five-slot BOARD with three distinct implementations, preserved all 24 artifacts on replay and exercised C#, C++, Rust and Python. DUAL accepted 144 transfers, completed 143 and cancelled one on reset. Icarus reran the expanded BOARD bench with all sources in rtl.json and detected both separate mutations deleting the second OR input of the EAST or WEST IRQ reduction. Routing uses forced raw lines. These tests do not establish physical CDC timing. No new Stryker campaign or unrestricted grammar fuzz campaign ran for this section.
- StrictDoc exported compiler.sdoc and review.sdoc under Ubuntu. DocForge rebuilt the manual.

## Correctness review G01 through G10

Windows .NET SDK 11.0.101, tree f643c6995d3560bdf317a9037cb776fc511099e7 based on 2842fab, before this evidence entry. The requirements RF-GAP-RDL, RF-GAP-RTL, RF-GAP-AXI, RF-GAP-EXPORT and RF-GAP-RETIRE are Draft. G19, G49, G83 and G98 share implementation with this work. See [translation](translate.md), [the system workflow](soc.md) and [AXI bursts](out-axi4.md).

- Run the Coverlet command under hierarchical composition with filter `FullyQualifiedName~Soc|FullyQualifiedName~TranslationAccessTests|FullyQualifiedName~Top3UtilityTranslators|FullyQualifiedName~SystemRdl|FullyQualifiedName~Axi`. A first attempt to rebuild CLI dependencies during a consumer run failed with a file lock. The first test run had 51 passes, an unrecognized JSON roconst alias and a Yosys timeout. Restoring the alias, rebuilding Core and rerunning with DOTNET_PROCESSOR_COUNT=2 passed 53 tests, none skipped. The 90-second hardware timeout was unchanged.
- Line/branch percentages from those tests were 78.37/58.47 for SpecImporters, 91.65/74.81 for UtilityTranslators, 92.03/78.81 for SocComposer, 96.96/84.72 for SocBindings, 100/82.50 for BindingAudit, 98.03/74.07 for SocModules and 84.81/76.13 for AuditPublisher. BusAdaptersGenerator measured 0/0 under that filter. HDL simulation is separate evidence. These figures exclude emitted code and external tools.
- TranslationAccessTests checked all 15 access kinds against four output formats and exercised malformed, unknown and recursive declarations. The board consumer command below compiled both ADC variants in one library, checked all five slots and ran C#, C++, Rust and Python. A locked rerun preserved all 22 product file timestamps. From the generated soc folder, `clang++ -std=c++20 -Wall -Wextra -Werror -pedantic -Wreserved-identifier -fsyntax-only -include board_soc.hpp probe.cpp` passed in Ubuntu. Compiling the header alone as a translation unit reported unused constants.
- SocExportTests corrupt six metadata values in each of the four APIs and check stale-output retirement, SVD fields and width. Generate examples/hierarchy/effects.soc.rfg, place effects_probe.py alongside demo_fields.py and run `python effects_probe.py`. It checked W1C and W1S writes and rejected generic mixed-effect, shadow and locked writes. The direct command callback must write a complete word. It does not implement an unlock protocol.
- The extended Icarus AXI and TL-UL bench failed on the baseline RTL. It passed 1688 checks with the fix, including 54 byte-addressed sequences with xorshift seed 49004. In separate temporary copies, changing the INCR step, wrapping mask, byte lanes, WLAST, RLAST and oversized transfer handling produced six detected failures. Verilator checked the four port widths. This is directed simulation and RTL mutation, not a full compliance proof. Stryker.NET 5.2.0 detected all four tested mutations of the BindingAudit declaration guard. The narrow filter excluded 123 mutations and 12 did not compile. The net11.0 probe used the source in a separate namespace, one DWord at 0x104 with GAIN at bits 7–4, matching declarations in all four languages and malformed or changed C# field, path, mask and expression cases. From the isolated Tests project run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 1 --disable-bail -m "**/BindingAudit.cs{$start..$end}" -r Dots -r Json -r ClearText -O $path`, selecting the condition beginning with `if (!declaration.Success` and ending before its throw.
- The first full run flagged stale AXI reference files. Regenerate examples 08 and 09 using the Release CLI with `--emit all` into their reviewed directories before testing. The rerun of `./scripts/verify_all.ps1` passed all eight gates, 273 .NET tests with zero skips and 11 Python tests. Yosys retained the two existing sync_pipe conversion warnings. StrictDoc 0.33.1 on Ubuntu exported both .sdoc files using the command below.

## System integration verification

RF-SOC-INTEGRATION remains Draft. Windows Release with .NET SDK 11.0.101 on tree `b2736ad332cf8fe013caec529803f7a22594a1fc`, based on 881dca1 before this evidence entry. See [system integration](soc.md) for the supported bus contract.

- Repeating the Coverlet command below passed 16 tests with zero skips, including seed 54219, malformed input, cache corruption and placement faults. Line/branch coverage for SocBindings was 96.49%/80.55%, SocFabric 100%/68.75%, SocModules 98.33%/68.75% and SocComposer 95.23%/76.66%. These measure the generators. They exclude the generated client programs and RTL. The StrictDoc export below succeeded.
- Run `dotnet run --file scripts/CheckSoc.cs -- $cli $d` from the repository root with the Release CLI and a fresh output directory. Icarus ran the generated ADC at EAST.ADC1 through the five-port fabric. All four field consumers passed with .NET, Ubuntu g++ 13.3.0, Rust 1.99.1 and Python 3.13.15. One cold run took 38596 ms and a locked replay took 4288 ms under varying host load. All 25 product files retained timestamps. The audit record is separate. These times are observations only.
- Copy examples/hierarchy and examples/03_minimal_direct.rfg together, build with `--jobs 3`, change ADC0 INITIAL from 2 to 6 in sensors.soc.cameo and rebuild without a lock. Both ADC0 maps, RTL and stamps changed along with the layout, manual, flat headers, SVD and audit. Other leaf files and the fabric retained timestamps.
- Three independent mutations of the generated board_fabric.sv were detected. Force hit[3] low, add four bytes to the slot 3 local address or replace its response slice with zero. For each separate copy in the soc directory run `iverilog -g2012 -s board_probe -o probe.vvp mutant.sv modules/EAST__ADC1/rtl/adc_regblock.sv $probe` with $probe pointing at examples/hierarchy/board_probe.sv, then `vvp probe.vvp`. The first produced a status failure and the other two produced read mismatches. This is targeted RTL fault injection, separate from the placement mutation campaign below. Simulation and Yosys structural checking leave timing, physical implementation and arbitrary temporal behavior unproved.

- All eight gates of `./scripts/verify_all.ps1` passed, including 241 .NET tests with no skips and 11 Python tests. The existing CDC examples triggered Yosys sync_pipe conversion warnings.

## Hierarchical composition

RF-SOC-HIER is Draft. Windows Release on .NET SDK 11.0.101, source tree `512eed6f942749c0392b4e347a06c607a4377c9f` based on 76dd400 before this evidence entry. Follow [the system chapter](soc.md) for the CLI, files and address conventions.

- The sample compiled five leaves from three distinct file and parameter combinations. Serial and parallel builds produced identical file contents. Tests checked reversed worker counts, timestamps, malformed declarations, recursion, parameterized resets, lock drift and post-placement faults. Seed 54219 exercised 48 layouts against exhaustive enumeration of a small aligned byte grid with a fixed hole. No counterexample was found. This finite test does not prove arbitrary placement.
- Build Release and put OSS CAD Suite on PATH. With Coverlet Collector 10.1.1's build/net8.0 directory as $adapter and a verified scratch directory $a, run `dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --filter 'FullyQualifiedName~Soc' --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[regforge]*'`. All 16 passed with no skips. Line/branch coverage was 96%/78.12% for SocPlanner, 93.75%/87.09% for SocLayout, 77.77%/61.84% for SocProject and 100%/50% for SocScript.
- Stryker.NET 5.2.0 on the SocLayout.Audit placement guard killed all 27 tested mutations. Sixteen compiler errors and 61 ignored mutations were excluded. The isolated net11.0 Subject used the records preceding SocPlanner in a probe namespace against Release Core. An xUnit probe checked a root at 4 spanning 12 bytes, a four-byte reservation and an eight-byte leaf at 8. It varied alignment, origin, requested offset, size, overlap and containment. From its Tests directory use `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/SocLayout.cs{$start..$end}" -r Dots -r Json -r ClearText -O $m` with offsets from the size-zero guard to its invalid-placement throw. This is a targeted guard test only.
- StrictDoc exported compiler.sdoc and review.sdoc using `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$a/requirements" --no-parallelization`.
- All eight gates in `./scripts/verify_all.ps1` passed, including 241 .NET tests with no skips and all 11 Python tests. Yosys reported sync_pipe memory conversion in existing CDC examples.

## Group placement verification

RF-PACK-GROUPS is Draft. The Windows checks used .NET SDK 11.0.101 on source tree `5f0cbdd51caf00466b2a7446b2bc4c3c0b07ac91` based on cf73ecf before this evidence entry. The existing native solver and Z3 cross-check were extended. No new package is required. Physical field positions feed the existing register model, so subsequent generation uses the ordinary bus, clock and shadow logic.

- Run the [two group examples](packing.md) from the root. For each source use `dotnet $cli generate $source -o $out --packing-mode verified --emit all` with a distinct output directory and Z3 on PATH. Z3 5.5.0 agreed with the native objectives. The settings manifests had the same SHA-256 digest `3D418997D2C946DD9A1F5166B2CBFF5618E93C0E6D8D3DA6A85EEA481B46FF7A`. Both read-only audits returned two words, six fields and no preferred splits. The verified 8-bit example with widths 5, 5, 3, 3 used two words with one split or three words with the pair held together.
- PackingGroupTests exercises malformed declarations, fast and optimal modes, reserved holes, ABI replay, rule changes and independent AUD102 fault injections for gaps, wrong order, shared exclusive words and avoidable splits. Seed 7419 generated 64 four-field inventories. Each optimum matched an independent enumeration of 256 word assignments. Seed 72961 generated 32 invalid option names, all rejected. These finite checks found no counterexample.
- After a Release build, put the OSS CAD Suite on PATH and use the Coverlet 10.1.1 adapter directory and an existing results directory. Run `dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --filter 'FullyQualifiedName~Packing' --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*'`. All 84 passed with no skips. Reported line/branch coverage was 93.87%/81.35% for NativeSolver, 100%/81.70% for PackingAudit, 97.89%/78.72% for PackingSession and 100%/100% for NativePack. LayoutSolver recorded 2.8%/0% because the external Z3 runs were separate.
- StrictDoc exported both inputs with `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$a/requirements" --no-parallelization`.
- Stryker.NET 5.2.0 ran in an isolated net11.0 Subject project with NativeSolver.cs, LayoutSolver.cs and the packing request records. The sibling xUnit Tests assembly had internal access. The mutation span starts at the exclusive word guard and ends before the move is yielded. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/NativeSolver.cs{$start..$end}" -r Dots -r Json -r ClearText -O $m` with those character offsets from the Tests directory. Probes exercised all eight combinations of ordering, contiguity and exclusivity, a three-member ordered exclusive run with a late pin and reversed pinned positions. Adding the last probe improved detection from 50 to 51 of 56 (91.07%). Five survived — a non-strict comparison after overlap rejection, two changes to an early adjacency check, XOR on disjoint masks and unsigned shift on an unsigned value. These appear redundant under current invariants, without a formal equivalence proof. The isolated build also reported nine compile errors and 520 ignored mutations. This scope excludes the frontends and audit.
- The repository run `./scripts/verify_all.ps1` passed all eight gates including 226 .NET tests (zero failed or skipped) and 11 Python tests. Yosys reported memory-to-register conversion of sync_pipe in the existing watchdog and spacecraft CDC examples. No tracked generated examples changed.

## C# host and serial verification

RF-HSE-SERIAL and RF-HSE-PARITY remain Draft. Based on ea9f123, tested source tree `996e08ece08627457cec1f5868c58cfcd5096108` before this evidence entry. SDK 11.0.101, Windows Release, System.IO.Ports 11.0.0. Python and the existing CI workflow are unchanged.

- The final Windows Release run of `./scripts/verify_all.ps1` passed all eight gates, with 201 .NET tests passed, zero failed or skipped, and all 11 Python tests passed. The generated examples had no tracked differences. DocForge built all 101 chapters.
- HseParityTests covers nine Python scenarios on checked-in maps. These exercise PING, lock sequencing, masked fields, shadow and burst, bad CRC status, mailbox writes, transport decorators and scrub, the StarTracker console, and scaled DAC and temperature conversions. HseAndDecoratorTests checks CRC-16 against 0x29B1 and both word orders. Top3UtilityTranslators checks the three translator fixtures, including hardening, enum and lock declarations.
- Run `dotnet run --project examples/startracker_e2e_demo -c Release` from the root. Two retries recovered across 68 logical requests. The C# simulator CLI on spacecraft_ctrl printed only PING and HEALTH by default. A separate --dump returned 28 rows.
- Linux x64 under WSL passed the private pseudo-terminal scenario. Publish with `dotnet publish tests/RegForge.SerialLoopback -r linux-x64 --self-contained true -c Release --artifacts-path "$a/linuxbuild" -o "$a/pty"` for a verified scratch directory $a and run RegForge.SerialLoopback on Linux. Verified the exact request, noisy reply, timeout, reopen at 9600 baud and disposal. Physical UART, baud accuracy and Windows COM drivers remain unmeasured.
- HseWireTests uses seed 47131 for payload and chunk fuzzing over 133 cases including the maximum 65535-byte payload, every truncated prefix of a short reply and an inflated length. CsCheck 5.0.2 also sampled 128 chunk sizes in 1..128 on one thread. No counterexample was reported. The successful CsCheck seed was not emitted. An initial TCP test timed out waiting for a thread-pool continuation under load. The test now queues the response first and checks request bytes independently.
- For Coverlet Collector 10.1.1 put OSS CAD Suite on PATH. After the Release build set $adapter to the collector build/net8.0 directory and use a verified empty results directory $a. Run `dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --filter 'FullyQualifiedName~Hse|FullyQualifiedName~Top3Utility' --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'`. All 36 passed, none skipped. Hse line/branch coverage was 86.60%/65.34%, RegForgeClient 92.14%/76.92%, RfgpWire and TcpRfgpTransport 100%/100%. SerialRfgpTransport covered 25% of lines on Windows. Its reported 100% branch figure excludes OS behavior. The Linux run is separate. One write-timeout assertion was strengthened after this coverage build.
- Stryker.NET 5.2.0 isolated SerialRfgpTransport.cs with Transport.cs, RfgpProtocol.cs and RegMapManifest.cs copied to a net11.0 Subject project with System.IO.Ports and internal access for Tests. A sibling Tests project referenced Subject and used HseWireTests with the main test package versions. From Tests run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/SerialRfgpTransport.cs" -r Dots -r Json -r ClearText -O $m` with $m the isolated project parent. After strengthening argument, diagnostic and timeout checks, 30 killed, three timed out, six uncovered and one survived (remaining time exactly zero). Stryker reported 82.50% including timeouts. 730 ignored and 36 compilation failures across the isolated build. This is a file-level campaign.
- StrictDoc 0.33.1 exported both documents with `strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir "$a/requirements" --no-parallelization`.

## Mandatory audit verification

RF-AUDIT-GATE, RF-AUDIT-HDL and RF-AUDIT-PUBLISH use the [mandatory audit rules](packing.md). The Windows source tree before evidence edits was `57a6426abb43f9851ce26e9ef38b822633f6e6cc`. The implementation uses C# for the compiler model and independent bit ownership, field placement, interval and consumer checks. This keeps both frontends on a single policy and avoids another runtime dependency. For RTL, [Icarus Verilog](https://steveicarus.github.io/iverilog/usage/command_line_flags.html) 14.0 development build s20260301-1318-g8b25229ed-dirty elaborated the selected bundle, while Yosys 0.71+164 ran [netlist checks](https://yosyshq.readthedocs.io/projects/yosys/en/v0.53/cmd/check.html) and [SAT](https://yosyshq.readthedocs.io/projects/yosys/en/latest/cmd/index_formal.html). Both are existing external toolchain programs. RegForge does not redistribute them. Full-hierarchy processing of one UART example was stopped after over 80 seconds. The implemented check elaborates the whole selected SystemVerilog bundle with Icarus and synthesizes the core for the structural checks.

- .NET SDK 11.0.101 and Coverlet 10.1.1 passed 172 tests with zero skips including 19 fault cases. The four-assembly measurement below recorded 12,853 of 14,429 lines and 6,557 of 9,379 branches. CLI process calls are outside this measurement. DeepAudit measured 100% line and 71.87% branch coverage, HardwareAudit 97.14% and 89.87%, AuditPublisher 76% and 61.36%. The fault suite includes missing artifacts, reversed shadow commit comparison, altered strobe lanes, duplicate assignments and stale publication. Recovery under a crash or failed rollback is unmeasured.
- Stryker.NET 5.2.0 tested two mutations of the required-file guard in ArtifactChecks. A focused build copied the artifact comparator and its two shared helpers into a separate namespace against Release Core. The probe exercised a valid, changed and missing JSON manifest. Removing the guard or blanking its message initially survived because a later lookup also threw an exception. The strengthened probe required InvalidDataException and the exact path. It killed both mutations, with 227 filtered and one compilation failure. The main tests now require AUD103 and the specific missing artifact after the recorded coverage run. This score applies only to that guard.
- Use `./scripts/check_audit.ps1 -Results $out` with a verified existing results directory after the Release build. It checks the example's file hashes, removes HDL tools from the child search path, retries generation with a reviewed lock and compares every output byte by digest. It passed. StrictDoc exported both requirements files. The new entries remain Draft.
- Testing the initial audit found that rebuilding dependencies could mask a missing requested core. The inventory gate now rejects that omission before the hardware checks. The read-only audit of examples/packing/audit.rfg reported 41 artifacts. All 11 numbered specifications generated successfully with all targets. The 74-file example recorded 9.31 seconds in the HDL step on this machine. This is one observation with other builds running.

## Native optimizer verification

RF-PACK-SEARCH and RF-PACK-MIN were exercised on Windows with .NET SDK 11.0.101. Source tree `01508b68b0b9ec15b29af351248264769ef3ce66` includes the code, tests and examples before these evidence notes.

The production search reuses .NET 64-bit operations and RegForge's existing constraints. [OR-Tools 9.15.6755](https://www.nuget.org/packages/Google.OrTools/9.15.6755) offers [bin assignment](https://developers.google.com/optimization/pack/bin_packing) under Apache 2.0. Its standard capacity model still needs interval, pin and group constraints and native runtime packages. The existing [Z3](https://github.com/Z3Prover/z3) 5.5.0 process remains a useful MIT-licensed reference but adds a deployment dependency. The bounded word representation makes native bit masks a practical way to avoid both dependencies in ordinary use. OR-Tools was evaluated from documentation only. [FsCheck 3.6.0](https://www.nuget.org/packages/FsCheck/3.6.0) is a private test dependency.

- Run `dotnet run --file scripts/PackingCampaign.cs -c Release` from the repository root with Z3 on PATH. Seed 26593 generates 2,048 five-field cases on 8-bit and 16-bit words, one hole, varying widths, alignment and optional grouping and pins. A separate SMT encoding checks satisfiability at the reported count and unsatisfiability one lower. For a rejected case it checks all five available words. Its only fixed word label is zero, so dense numbering suffices. This campaign tests one access class. It does not establish global solver correctness.
- The final campaign matched all 1,808 feasible and 240 infeasible cases with 26,808 native placement probes. After one warm-up per mode, 25 calls to RegisterPacker.Pack on the JSON sensor produced five words and eight probes each. The totals were 18.2 ms optimal, 11.1 ms fast and 16,423.4 ms verified. These single-run observations include compilation of generated source, concurrent local verification activity and a fresh Z3 process for each verified call. They do not compare isolated solver throughput.
- With Z3 absent from PATH both native examples generated RTL and manifests. The JSON example produced five words in both optimal and fast modes. Verified rejected missing Z3 and fast rejected a freeze. With Z3 restored verified and optimal proposals were byte-identical. Both native testbenches and the external sensor simulation passed. Unlocked native examples gave schema 0xFD62EB32. The prior lock reproduced 0x5FBF7B33 and the exact manifest hash in the historical results below. Preserve reviewed locks when upgrading.
- The xUnit run passed 153 tests with no failures or skips. ExactPackingTests uses CsCheck, Hedgehog and FsCheck for unit flags, physical pins and group capacity. Those framework runs used automatic seeds with no failing counterexample. Coverlet 10.1.1 recorded 12,423 of 13,997 lines and 6,231 of 8,952 branches across the four assemblies. NativeSolver recorded 97.56% line and 78.26% branch coverage. CLI process tests and the separate Z3 campaign are outside those measurements.
- Stryker.NET 5.2.0 killed both selected mutations of the native mask collision test. The isolated subject compiled the two solvers and RegisterPacker in a separate namespace against the Release Core DLL. Ten tests ran, 630 mutations were filtered and ten failed compilation. This measures only the collision condition.
- StrictDoc exported both requirements files. The proof command below with Dafny 4.11.0 reported 11 verified, zero errors, compiled the reference to C# and passed the existing address and rounding comparisons. The new rollback, equivalent mask and capacity results apply to the [specified operations](proofs.md). The generated reference is separate from production. No proof of the complete search is claimed.

## Native packing verification

RF-PACK-NATIVE, RF-PACK-PINS and RF-PACK-LOCK use the [native and external workflows](packing.md). Windows source tree `f0f4a7cd3804bfceaa187bf4c020f4e7f661f7b4` includes the implementation, examples and tests before this evidence update. The changed code reuses the existing Z3 5.5.0 SMT-LIB process and System.Text.Json. No additional solver, scripting runtime or parser dependency was needed.

- With .NET SDK 11.0.101, the Release xUnit run passed 147 tests with no failures or skips. NativePackingTests checks mixed allocation, equivalent manifests, shadow separation, explicit offsets, named clocks, group placement, metadata, invalid scopes and lock drift. The malformed bit campaign uses seed 30571 for 128 out-of-range inputs. PinPackingTests includes sparse word labels and aligned boundaries. The independent small occupancy search in PackingTests retains seed 14803.
- Run the two native examples with the commands in the packing chapter. Both examples produced schema 0x5FBF7B33. Both replays with Z3 absent from PATH and both original generations gave SHA-256 `9FBFB21C0776689873972673170BB7B333D78CD1B0C0AD87F794C080A2439CAA` for sensor.regmap.json. Changing GAIN_WIDTH to 6 rejected the script lock. A second freeze to an existing file failed without changing its hash.
- Compile each generated sensor_hardening_prims.sv and sensor_regblock.sv with tests/conformance/native_packing_tb.sv using Icarus Verilog `-g2012 -Wall -s native_packing_tb`. Both vvp simulations passed. They exercise manual words, the pinned flag, the reserved nibble, the timing group and the shadow commit. These directed simulations do not prove general hardware correctness.
- Coverlet collector 10.1.1 measured 12,399 of 13,871 lines and 6,171 of 8,806 branches using the four-assembly filter below. LayoutSolver measured 93.18% lines and 79.03% branches. PackingSession measured 97.61% and 77.38%. The CLI assembly reported zero in-process coverage. CLI checks above used separate processes. StrictDoc exported compiler.sdoc and review.sdoc successfully. The new requirements remain Draft.

The full `./scripts/verify_all.ps1` run passed all eight gates, including 11 Python tests. For Stryker.NET 5.2.0, a whole-Core project did not finish its initial phase in ten minutes and was stopped. The focused run compiled RegisterPacker.cs and LayoutSolver.cs in a separate namespace against the Release Core DLL with PinPackingTests and two workers. The mutation span covers the pin predicate from `if (f.Word < 0` up to the invalid-pin throw. Of 448 generated mutations, 425 were filtered out and nine failed compilation. Initially nine of 14 tested mutations were killed. The other five bypassed early validation but failed later. Requiring the specific validation error killed all 14 on the rerun at tree `9191f91b0dfe9e719d557ab9dab994d186691c21`. Only test assertions changed after coverage. This score covers that predicate alone.

## Optimal packing

The [planner](packing.md) was tested on Windows with SDK 11.0.101 and Z3 5.5.0. RegForge source tree `798862daef7ac8cdf2d98600cd29ea16c6b8d642` includes the example, solver and tests before final documentation edits. The planner uses the same Z3 executable as the proof runner through SMT-LIB. This reuses the existing tool without adding a native solver dependency to the compiler. A capacity-only bin packing model would miss bit positions, alignment and reserved holes.

- RF-PACK-MIN passed 23 cases in PackingTests. Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~PackingTests` after checking the test directory. The independent exhaustive byte-mask search uses seed 14803 for 16 small inventories with varying widths, alignment and one excluded bit. No mismatch was found. A separate test with three five-bit fields in eight-bit words rejects the two-word capacity bound and finds three.
- RF-PACK-PUBLISH used the CLI instructions on the packing page. The eight-field example produced five words, one additional clock domain and schema 0x84777144 on this run. LogForge recorded eight fields and five registers. A second pack to the same destination failed and left the original hash unchanged. The proposal passed validation and generated SystemVerilog, C99 and JSON.
- Icarus Verilog compiled the three generated RTL files and tests/conformance/packing_tb.sv with `-g2012 -Wall -s packing_tb`. Simulation passed reserved bits, adjacent-word isolation, delivery of the timing group across two clocks, the live input and the two-write shadow commit. The RegForge CI workflow contains the full replay commands. This is a single simulation case. The optimizer certifies word count only for its declared constraints.
- Coverlet 10.1.1 ran 118 tests with zero failures or skips. LayoutSolver measured 92.00% line and 73.91% branch coverage. RegisterPacker measured 91.20% and 77.63%. The four-assembly measurement recorded 11,750 of 13,622 lines and 5,703 of 8,470 branches. Cameo and the CLI reported zero coverage in this run. A simultaneous build and test attempt conflicted with instrumentation of the shared Release directory. Avoid comparing aggregate percentages across runs. Run verify_all separately from coverage.

Stryker.NET 5.2.0 killed 8 of 10 selected search-bound mutations. Two survived. Subtraction in place of addition and Max in place of Sum weaken the starting bound. They can add unsuccessful probes while still reaching the correct minimum. The tests check the answer and do not assert a probe count. No broader mutation score is claimed.

To reproduce the focused mutation run, reference the other Core sources as a support assembly from an isolated net11.0 Subject project containing the two Packing files. In a matching xUnit project use PackingTests with the example path resolved against the checkout and omit the randomized oracle for this mutation pass. Set start and end to the character offsets of `int lower =` and the following push command's input.WriteLine statement in LayoutSolver.cs. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/LayoutSolver.cs{$start..$end}" -r Dots -r Json -r ClearText -O $results` from the test directory with an isolated destination.

## Solver and compiler verification

The [proof runner](proofs.md) and compiler changes use source tree `5b962611f6d1bc701d5ce5cdba08e45a71fd3b15` based on `7d4a3e2`. Manual edits are separate. The proof runner received a final whitespace cleanup. StrictDoc 0.33.1 exported the compiler and review documents. The four proof contracts remain inferred drafts.

- Running `./scripts/check_proofs.ps1 -Results $root` with Z3 5.5.0 and Dafny 4.11.0 verified seven Dafny obligations without errors. The compiled C# reference agreed with RegForge on two address cases and 1,041 signed quarter steps.
- All 80 Z3 counterexample queries returned unsat. Two model field operations, sixteen model wire order and length combinations, one establishes the syndrome parity implication and 61 check concrete Hsiao matrices. The implementation checks covered 2,080 field layouts and 61,836 one- or two-position corruptions of zero codewords.
- As negative controls in disposable copies, changing the size comparison in Fits from inclusive to strict caused a failed Dafny postcondition. Removing the clearing mask from updated in the SMT query yielded sat. A small reproducer is width one, position zero, original word one and replacement zero. OR alone leaves the selected bit high.
- The original Release CLI accepted a two-word memory at byte 0xFFFFFFFFFFFFFFFC with four-byte stride and eight address bits. The rebuilt CLI reports DRC022 and exits 2. AddressProofTests includes the malformed input, nested overlaps, zero stride, exact limits and 512 fresh CsCheck pairs compared with slot sets. Successful samples have no recorded seed. Preserve the printed seed if CsCheck fails.
- SDK 11.0.101 ran 94 Release tests, with no failures or skips. Using the Coverlet 10.1.1 command below, the four selected assemblies recorded 12,002 of 13,406 lines and 5,760 of 8,226 branches. DesignRuleChecker reached 90.22% line and 85.71% branch coverage. Solver executables, the standalone proof runner and generated Dafny code are outside this instrumentation.

### Address mutation follow-up

All eight local gates passed on the production changes, including 94 .NET and 11 Python tests. A GHDL initialization warning and Yosys sync_pipe expansion warning remain. The later test-only revision of AddressProofTests.cs (Git blob `ce8fdf0b93bb6182e94b375766856d885dfb46e3`) passed all 95 .NET tests with zero skips. Final coverage was 12,003 of 13,406 lines (89.53%) and 5,761 of 8,226 branches (70.03%). DesignRuleChecker reached 90.45% and 86.05% respectively.

Stryker.NET 5.2.0 tested 34 mutations in the address loop. Both the full Core source assembly and a smaller subject detected 28 initially. After adding diagnostic assertions and a direct model test for empty windows and scalar depth, the smaller subject detected 33 of 34 (97.06%). The remaining change replaces greater-than with greater-than-or-equal when recording the largest exclusive end. On a tie it can change the name in a later collision diagnostic, while keeping the same extent and rejection decision.

To repeat, use isolated net11.0 Subject and Tests projects with the same package versions as RegForge.Tests. Copy AddressProofTests.cs into Tests. For the focused run keep DesignRuleChecker.cs and RegForgePipeline.cs in Subject. Reference a support assembly with the remaining Core sources excluding SocComposer.cs, granting Subject internal access and inlining the unchanged MagicId value 0x52464731u in the five software generators to avoid a circular dependency. In the checker text set start to the character offset of `ulong step = block.AddrStride` and end to the following `if (reg.Width != block.DataWidth)`. Run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/DesignRuleChecker.cs{$start..$end}" -r Dots -r Json -r ClearText -O $results` from the checked Tests directory with a separate output directory. Excluded and noncompiling mutants are outside the score.

## Engineering manual validation

The expanded edition uses the compiler at `d04fe42` with SDK 11.0.101. The [index](index.md) originally grouped 100 pages into workflows, design topics, worked maps, target guides, diagnostics and verification. DocForge built all pages in strict mode with zero diagnostics. Navigation order also determines the intended book order. Keep the two lists synchronized.

- Each of the 37 output guides names a single selector and an eligible input. RegForge generated each selection into a separate directory. Each named output was present. These checks establish file selection for the stated examples. They do not certify downstream integration.
- The 11 inspect commands completed on the default block inputs. The worked maps use the default checked-in manifests. Parameter changes can alter the maps.
- Additional CLI checks covered GPIO validation and generation, YAML validation, the two-channel Cameo override, PeakRDL translation and validation of the result, a same-input ABI comparison, SoC composition and a simulated PING and HEALTH exchange. The exercises that suggest changing a design or driving a simulator are instructions for the reader unless separate evidence records their execution.
- The diagnostic reference groups 52 message templates from DesignRuleChecker.cs. Parser, frontend and downstream tool messages have separate sources.

## Calibration and error correction properties

[Issue #16](https://github.com/jeffadickson/RegForge/issues/16) came from a Hedgehog failure. The first case shrank four times to exponent 53 and raw key 1. C#, C++ and Python returned 0 for a stored 1. The test now runs that case unconditionally before sampling fresh tables. Both slopes, unit conversion and interpolation at representable midpoints are checked. The [calibration corpus](calibration.md) preserves the same failure across all five clients.

- RF-PROP-KNOT replay tokens from the failing property were `0_7138870178949033722_8091252983329210377_2-4-5-6` and `0_10114475555886301257_1678304777469709527_6`. The literal regression is independent of the original shrink path.
- RF-PROP-BOUNDARIES uses [CsCheck 5.0.2](https://www.nuget.org/packages/CsCheck/5.0.2) for two single-threaded samples of 4,096 cases each. The integer reference rounds quarter steps and clamps to a signed or unsigned width of 2 through 32 bits. The second sample varies 64-bit data, a damaged data bit and an additional check bit. It supplements the fixed-word exhaustive position tests.
- [Hedgehog 2.0.4](https://www.nuget.org/packages/Hedgehog/2.0.4) supplies shrinking for table inputs and malformed source. Repeated raw keys with increasing readings must yield DRC068 and no files. The fixed malformed corpus retains seed 87009. Both packages are private test dependencies under Apache-2.0. Hedgehog adds F# dependencies to the test runner.
- Run `dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~RegisterPropertyTests` from the checkout after checking that the test directory exists. Keep the CsCheck seed printed on failure for the Sample seed argument, or the Hedgehog token for Recheck with unchanged generators. Successful random samples use fresh seeds. The shared corpus and minimized case run on every invocation of the full suite.

Verification used tree `57f07ad94663618d7a162337eb3af833e53bf2dd` based on `216ddf4` before adding this evidence. SDK 11.0.101 ran 83 Release tests with zero failures or skips. All 30 shared vectors passed per client after regenerating with the rebuilt CLI. A run started during the build used the previous C++ header and reproduced the original failure. Confirm the CLI build has completed before running check_conformance.ps1. LogForge accepted 56 records from four invocations. StrictDoc exported both requirements documents.

Coverlet collector 10.1.1 reported 11,995 of 13,403 lines (89.49%) and 5,750 of 8,222 branches (69.93%). FieldManifest reached 95.23% and 90.00%, CppHeaderGenerator 97.99% and 77.55%. CLI subprocesses contributed no coverage. These percentages exclude Python and generated clients. To repeat after a Release build, set adapter to the collector's build/net8.0 directory and a to a fresh results directory.

```powershell
foreach ($path in @('tests/RegForge.Tests', $adapter, $a)) {
    if (!(Test-Path -LiteralPath $path -PathType Container)) { throw $path }
}
dotnet test tests/RegForge.Tests -c Release --no-build -p:BuildProjectReferences=false -m:2 --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $a -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'
```

Stryker.NET 5.2.0 killed 6 of 8 mutations in the exact-key branch and following comparison (75%). The surviving change from less-than to less-than-or-equal only affects equality, which the preceding branch already handles. Removing the break recomputes the same sample at the next segment's lower bound. No difference appeared for these inputs. Signed zero was not distinguished. This score excludes 222 ignored mutations and 23 compile errors outside the selected lines.

To reproduce that narrow scope, copy RegMapManifest.cs alone to a net11.0 Subject project and reference it from an isolated xUnit project with the same package versions as RegForge.Tests. Keep only InteriorKnotRetainsStoredValue and its ExactKnot helper, omitting both RegForge.Core imports. Set start and end to the character offsets of the first exact-key condition and the next double t declaration in the copied file. From the isolated test directory run `dotnet stryker -p Subject.csproj --target-framework net11.0 -c 2 --disable-bail -m "**/RegMapManifest.cs{$start..$end}" -r Dots -r Json -r ClearText -O $m` with a checked output directory. No mutation score is claimed for other clients or properties.

## AXI4-Lite and APB4 verification

The adapter checks use RegForge source tree `b5fafbbdc9f4de7244c0db6f8fb79219a0e2c128` based on `b278f57`, with the pinned SDK 11.0.100. Manual updates are separate. All eight local gates passed, including 79 .NET and 11 Python tests. The two builds reported 5 and 440 CS1591 documentation warnings in Cameo and SharpTestBench respectively. The verification script accepts these warnings. Use the [setup commands](index.md) to run the adapter fixture. It runs at the end of check_conformance.ps1 and in the existing Linux CI job.

- RF-ADAPTER-AR reproduced issue #15 before the fix. The idle read slot was unavailable and the Yosys combinational fan-in check rejected the original io_hub AXI4-Lite slave, watchdog_ctrl AXI4-Lite CDC slave and io_hub AXI-to-RISC bridge. The previous bridge included the native grant in the output cone. The same three checked-in designs passed after regeneration. The script repeats the check on all eight AXI output ports of each generated probe. Yosys 0.33 reports register expansion of the CDC sync_pipe array.
- RF-ADAPTER-TRANSFER and RF-ADAPTER-APB used seed 51972 for 2,053 byte-model requests per path. Icarus passed 8,212 replay requests. In addition, each AXI path completed 64 reads and 64 writes with both sources saturated. Measured durations for that burst were 320 bus cycles on the direct wrapper, 1,436 across the clock crossing and 513 with the throttled native grant. These figures describe the [test conditions](rtl.md) only. APB ran consecutive transfers and finished its trace including setup in 4,116 cycles.
- Coverlet 10.1.1 reported 79 .NET tests passed, zero failed and zero skipped. It measured 11,990/13,399 lines (89.48%) and 5,745/8,222 branches (69.87%) in Core, Cameo, HSE and CLI. The in-process collector reports zero for the separate CLI process. Both GenerateAxi4LiteWrapper and GenerateApb4Wrapper reached 100% lines and branches. GenerateCdcBusBridgeWrapper measured 95.75% and 79.62%, GenerateAxiToRisc 92.45% and 50%. These percentages describe C# methods, not RTL coverage.
- StrictDoc 0.33.1 exported both files with 58 compiler contracts and eight review contracts. The three adapter contracts are inferred drafts. The separate empty-return campaign detected 55/55 faults on eight inputs.

### Adapter mutation scope

The isolated Stryker.NET 5.2.0 subject contains the original source of EmitReadSlot, GenerateAxi4LiteWrapper and GenerateApb4Wrapper. Other helper methods remain in the support assembly. The test compares complete outputs against reviewed examples and checks reset expressions and parameter lists. CDC and RISC wrapper bodies are outside this Stryker scope. The traffic simulations run separately from Stryker.

The first full run detected 507 mutations. Eight survived and four were uncovered. All twelve involved comma placement when a wrapper passes multiple timeout parameters. Three further mutations did not compile and 13 were excluded by Stryker. The test now exercises four parameters on both wrappers using the watchdog register model. A focused second run detected all 36 changes on the four affected lines, including the 12 that escaped the first run. The two reports account for 519 distinct detected mutations, with 24 overlapping detections. This is a combined result, not a single full rerun.

Run this from the checkout after [setup](index.md). Keep reference examples stable during the campaign.

```powershell
if (!(Test-Path -LiteralPath 'scripts' -PathType Container)) { throw 'Use the repository root' }
if (!(Test-Path -LiteralPath $out -PathType Container)) { throw 'Missing results directory' }
$adapters = Join-Path $out 'adapter-mutations'
if (!(Test-Path -LiteralPath $adapters -PathType Container)) { New-Item -ItemType Directory -Path $adapters | Out-Null }
./scripts/mutate_generators.ps1 -Adapters -Results $adapters
```

To retry after improving tests, keep the original JSON report and pass its path via `-RetryReport` alongside `-Adapters` and a fresh results directory. The script checks the subject text, reselects the affected lines and verifies that each formerly undetected mutation matches by ID, location and replacement and was killed. If the generated subject changes, start a new full campaign.

## Extended RTL and routing verification

On 2026-12-12 the extended checks used source tree `7772e774fb6916989ff492f6668a2be3067aecfb` on base `87458d7`. That tree includes the regenerated examples, tests and requirements. Manual pages are separate. All eight local verification gates passed, including 78 .NET and 11 Python tests. Use the commands below with the same tool versions. Run the full routing campaign without `-NativeOnly`. Finish regenerating the examples before starting the campaign and leave its reference files unchanged until it finishes.

- RF-BUS-ORDER reproduced read 1 of the SpaceWire trace returning 0x400A1234 instead of bus-ordered 0x34120A40. RF-BUS-STEP checks step 1 and the unlocked bit at row 11. RF-BUS-W1C reproduced row 13 returning 0x550000A8 instead of 0x550000A0 after read order was corrected.
- Icarus and GHDL each passed all 17,437 direct transactions on freshly generated code. GPIO contributed 8,197 (seed 31831), SpaceWire 8,215 (seed 74129) and masked events 1,025 (deterministic). See [bus replay](rtl.md) for the exhaustive single-bit truth table and the limits of this simulation. GHDL also analyzed the eleven example register blocks with `ghdl -a --std=08` in an isolated work library.
- MaskedEventSlicesRespectTheDataBoundary compiled 56 legal slices and required DRC053 without artifacts for 56 invalid extensions into the mask. Only 32-bit transactions were simulated. The 27 shared numeric cases passed again on each of the five clients.
- Coverlet 10.1.1 measured 11,971/13,383 lines (89.44%) and 5,736/8,224 branches (69.74%) for Core, Cameo, HSE and the CLI with 78 tests passed, zero failures and zero skips. VhdlGenerator itself measured 99.73% lines and 98.18% branches. This measures generator execution. The CLI still reports zero in this in-process scope and no HDL coverage metric was collected.
- Stryker.NET 5.2.0 with early cancellation disabled completed the previously interrupted routing scope on `87458d7`. Of 226 selected mutations, 187 were detected and 39 survived. Some removed a file from both individual and combined output. The new contract uses independent counts of 74, 57, 66 and 56 for the four reviewed example directories, checks each path and its content, exercises each storage protection separately and requires the static allocation diagnostic on both C++ files. The second run detected 226/226 with zero survivors and zero timeouts. The two JSON reports matched on selected IDs, lines and replacements. Both classified 42 compile errors and 170 ignored mutations outside the score. This score covers routing, not all generator internals. The separate empty-return campaign detected 55/55 replacements across eight inputs.
- StrictDoc 0.33.1 exported 55 inferred compiler contracts and eight review contracts. The three new contracts remain drafts. That run used the original six-page DocForge configuration.

## Earlier verification

The 2026-12-12 Windows run tested the RegForge source represented by Git tree `5b9164ca77cfbbe79128a22eaaa49e0a9b77b80d` in commit `cc7b2d3` on base `87f0aaa`. The tree includes regenerated examples, test sources, the CI step and compiler requirements. Manual pages, README and the focused mutation runner option were added separately. Use the .NET 11.0.100 SDK, initialized submodules and the repository's normal tool setup. Keep raw reports outside the checkout.

## Earlier results and scope

All eight local verification gates passed. The run included 71 .NET tests and 11 Python runtime tests, regeneration, simulation, synthesis checks and the native and generated host suites. Existing tool warnings included GHDL startup metavalues and Yosys replacing sync_pipe with registers. [Linux CI run 20](https://github.com/jeffadickson/RegForge/actions/runs/49036372468) passed on the same revision.

- RF-NEGATIVE and RF-WIDE reproduced the two reported errors. The first eight numeric test cases had six failures before correction. The C# property checks enumerate unsigned widths 1–16 and signed widths 2–16 at slopes +1 and −1 with offset 3. Wider widths use 256 exactly representable samples per width and direction, seed 82209. Explicit cases include 2^52 + 1, 2^63, saturation at 2^64 and the binary64 predecessor of 0.5.
- RF-DRC exercised 96 duplicate-knot inputs with seed 87009 and four invalid slopes. Each produced errors without artifacts. This is a bounded grammar test. It does not explore arbitrary syntax.
- RF-LANGUAGES passed 27 shared bidirectional cases per client across C99, C++20, Rust, Python and C#. GCC and G++ 13.3.0 ran with undefined-behavior and floating-cast-overflow sanitizers. Python was 3.12.3 and rustc was 1.99.1. Native tests ran under Ubuntu 24.04 on WSL with the Windows Rust fallback.
- RF-BUS first diverged at row 3. VHDL read zero instead of 0x4137. Icarus 12.0 and GHDL 4.1.0 each passed all 8,197 transactions after correction, seed 31831. The independent model covers one direct GPIO block. This is finite simulation. It provides no proof for other register modes or bus protocols.
- RF-LOG passed offline ingestion with LogForge.Core from LogForge `2fc016c`. The parser accepted 56 records grouped into four runs, including the rejected validation. The HTTP sink was outside this check.
- StrictDoc 0.33.1 exported both requirement documents, including 52 new draft contracts and eight earlier review contracts. The selector inventory checks 37 emitter IDs. Requirements remain subject to engineering acceptance.

## Earlier coverage

Coverlet 10.1.1 recorded 71 passed, 0 failed and 0 skipped. Across Core, Cameo, HSE and the CLI it reported 11,956/13,368 lines (89.43%) and 5,719/8,212 branches (69.64%). The in-process breakdown was as follows.

| Component | Lines | Branches |
| --- | ---: | ---: |
| RegForge.Core | 93.01% | 74.11% |
| RegForge.Cameo | 76.39% | 51.05% |
| RegForge.Hse | 83.09% | 66.12% |
| regforge CLI | 0% | 0% |
| FieldManifest within HSE | 95.06% | 87.77% |
| PhysicalCode within Core | 28.43% | 65.62% |

The CLI runs separately during conformance and event ingestion. The adapter does not record these executions, including native lookup-table emission. Native libraries, Python, F# drivers and HDL were exercised separately and have no coverage percentage here. A separate run limited to Core and Cameo reported 11,434/12,393 lines (92.26%) and 5,473/7,517 branches (72.80%).

## Earlier mutation campaigns

The supplemental F# driver injected an empty return at the entry of each public block-bodied Generate, Render or Wrap method in a disposable copy. It checked the unmodified baseline against committed artifacts before activating one fault at a time. All 55 replacements were detected across eight RFG inputs. This catches gross output loss. A golden file may share a semantic error with its generator.

Stryker.NET 5.2.0 selected 226 pipeline routing mutants. Repeated VSTest cancellation and session failures left eight console processes for two workers. The run was stopped after about 22 minutes. That interrupted attempt produced no score. The subsequent full results are recorded above. The focused retry disables early cancellation and restricts mutation to the C99 and Rust selection and path construction statements. The first focused run caught six of eight mutations. Empty category strings at lines 222 and 225 survived because isolated and combined output were equally wrong. The test now verifies each category against its artifact directory, with a specific mapping from tb to testbench. The repeat caught all eight selected mutations, with zero survivors or timeouts. Stryker classified 388 as ignored and 42 as compile errors. Neither group contributes to the score. The rerun used Git blobs `3d7ef6ced9980ba5ebb0d65628e8a4ba34b4b7ac` for GeneratorContractTests.cs and `95488283bef4d03c79e64e7f17286b1b06bc35f3` for mutate_generators.ps1.

Omit `-NativeOnly` to run the full routing campaign in a new results directory. Neither campaign enumerates every possible change inside every template.

## Reproduction

Run the [initial setup and conformance checks](index.md) and the [LogForge audit](logging.md). Use the same fresh results directory and the installed dotnet-stryker 5.2.0 tool. The Stryker project isolates the actual pipeline from unmutated support code. Its scratch assembly uses the system temporary directory. The second campaign compiles under the results directory.

```powershell
foreach ($dir in @('scripts', 'tests/conformance', 'tests/RegForge.Tests', 'docs/engineering', $out)) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
./scripts/verify_all.ps1
dotnet fsi tests/conformance/EmitterFaults.fsx $out
if ($LASTEXITCODE) { throw 'Emitter campaign failed' }
$routing = Join-Path $out 'routing'
if (!(Test-Path -LiteralPath $routing -PathType Container)) { New-Item -ItemType Directory -Path $routing | Out-Null }
./scripts/mutate_generators.ps1 -Results $routing -NativeOnly
$adapter = Join-Path $env:USERPROFILE '.nuget/packages/coverlet.collector/10.1.1/build/net8.0'
if (!(Test-Path -LiteralPath $adapter -PathType Container)) { throw 'Missing Coverlet adapter' }
dotnet test tests/RegForge.Tests -c Release --no-restore -p:BuildProjectReferences=false -m:2 --test-adapter-path $adapter --collect 'XPlat Code Coverage' --results-directory $out -- 'DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Include=[RegForge.Core]*,[RegForge.Cameo]*,[RegForge.Hse]*,[regforge]*'
if ($LASTEXITCODE) { throw 'Coverage run failed' }
strictdoc export docs/compiler.sdoc docs/review.sdoc --formats html --output-dir (Join-Path $out 'requirements') --no-parallelization
if ($LASTEXITCODE) { throw 'StrictDoc export failed' }
```

Use DocForge CLI from `c075304` built with SDK 10.0.404. Set DOCFORGE_BIN to the directory containing DocForge.Cli.dll. The strict 101-page build writes to the ignored docs/engineering/site directory. The ordered book editions are in `_docforge/book/print.html` and `_docforge/book/manual.epub` beneath that site. Serve that directory as the website root because navigation and assets use root-relative paths.

```powershell
if (!(Test-Path -LiteralPath 'docs/engineering' -PathType Container)) { throw 'Use the repository root' }
if (!(Test-Path -LiteralPath $env:DOCFORGE_BIN -PathType Container)) { throw 'Missing DocForge build' }
dotnet (Join-Path $env:DOCFORGE_BIN 'DocForge.Cli.dll') build --config docs/engineering/docforge.json --diagnostics json
if ($LASTEXITCODE) { throw 'Manual build failed' }
```

## Implementation choices

The host uses [Math.Round](https://learn.microsoft.com/en-us/dotnet/api/system.math.round?view=net-11.0) with explicit midpoint behavior. Freestanding targets must support constexpr or no_std use. They compare against limits before casts and round the fractional remainder. See the [Rust cast rules](https://doc.rust-lang.org/reference/expressions/operator-expr.html) and [Stryker.NET configuration](https://stryker-mutator.io/docs/stryker-net/configuration/). No additional production library is required.
