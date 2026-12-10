export function copyCeiling(range, unit = "unit") {
  const exclusive = /^\\[(\\d+),(\\d+)\\)$/.exec(range);
  const inclusive = /^\\[(\\d+),(\\d+)\\]$/.exec(range);
  const open = /^\\[(\\d+),\\)$/.exec(range);
  const parsed = exclusive ?? inclusive;
  if (!parsed && !open) throw new Error(`${unit}: unsupported MFM pricing range "${range}"`);
  const start = Number((parsed ?? open)[1]);
  const end = parsed ? Number(parsed[2]) - (exclusive ? 1 : 0) : null;
  if (end !== null && end < start) throw new Error(`${unit}: invalid range "${range}"`);
  return end ?? (start > 1 ? start : null);
}
