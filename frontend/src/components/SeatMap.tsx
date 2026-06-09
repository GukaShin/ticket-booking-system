import { useMemo } from 'react';
import type { SeatDto } from '../types';

interface Props {
  seats: SeatDto[];
  mySeatId?: string | null;
  onSelect: (seat: SeatDto) => void;
}

export default function SeatMap({ seats, mySeatId, onSelect }: Props) {
  const sections = useMemo(() => {
    const map = new Map<string, Map<string, SeatDto[]>>();
    for (const s of seats) {
      if (!map.has(s.section)) map.set(s.section, new Map());
      const rows = map.get(s.section)!;
      if (!rows.has(s.row)) rows.set(s.row, []);
      rows.get(s.row)!.push(s);
    }
    return map;
  }, [seats]);

  return (
    <div className="seatmap">
      <div className="stage">STAGE</div>
      <div className="legend">
        <span className="dot"><span className="swatch" style={{ background: '#38bdf8' }} /> Available</span>
        <span className="dot"><span className="swatch" style={{ background: '#f59e0b' }} /> Reserved</span>
        <span className="dot"><span className="swatch" style={{ background: '#94a3b8' }} /> Sold</span>
        <span className="dot"><span className="swatch" style={{ background: '#22c55e' }} /> Yours</span>
      </div>

      {[...sections.entries()].map(([section, rows]) => (
        <div className="section-block" key={section}>
          <h4>Section {section}</h4>
          {[...rows.entries()].map(([row, rowSeats]) => (
            <div className="seat-row" key={row}>
              <span className="row-label">{row}</span>
              {rowSeats
                .sort((a, b) => a.number - b.number)
                .map((seat) => {
                  const mine = seat.id === mySeatId;
                  const cls = mine ? 'mine' : seat.status.toLowerCase();
                  const disabled = seat.status !== 'Available';
                  return (
                    <button
                      key={seat.id}
                      className={`seat ${cls}`}
                      disabled={disabled}
                      title={`${section}-${row}${seat.number} · $${seat.price}${disabled ? ` · ${seat.status}` : ''}`}
                      onClick={() => onSelect(seat)}
                    >
                      {seat.number}
                    </button>
                  );
                })}
            </div>
          ))}
        </div>
      ))}
    </div>
  );
}
