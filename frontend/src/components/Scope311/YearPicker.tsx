import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";

type Props = {
    year: number;
    onChange: (year: number) => void;
};

//a drop-down list for choosing the reporting year.
//it doesnt store the year itself, the page does that and gets told when it changes.
function YearPicker({ year, onChange }: Props) {
    //This year and back to 2020, newest first
   const years: number[] = [];
   const thisYear = new Date().getFullYear();
   for (let listYear = 2020; listYear <= thisYear; listYear++) {
    years.push(listYear);
   }

   //where the chosen year sits in the list
   const index = years.indexOf(year);
   const hasPrevious = index > 0;
   const hasNext = index >= 0 && index < years.length - 1;

   return (
    <div className="energy-year-picker" role="group" aria-label="Välj år">
    <button
        type="button"
        aria-label="Föregående år"
        className="energy-year-arrow"
        disabled={!hasPrevious}
        onClick={() => onChange(years[index - 1])}>
        <ChevronLeft size={16}/>
    </button>

    <div className="energy-year-value">
        <CalendarDays size={16} className="text-secondary"/>
        <select
            aria-label="År"
            className="energy-year-select"
            value={year}
            //e.target.value is text, Number() turns it into a number
            onChange={(event) => onChange(Number(event.target.value))}>

            {years.map((listYear) => (
                <option key={listYear} value={listYear}>
                    {listYear}
                </option>
            ))}
        </select>

      </div>
         <button
            type="button"
            aria-label="Nästa år"
            className="energy-year-arrow"
            disabled={!hasNext}
            onClick={() => onChange(years[index + 1])}>
          <ChevronRight size={16}/>
        </button>
     </div>  
   );
}

export default YearPicker;