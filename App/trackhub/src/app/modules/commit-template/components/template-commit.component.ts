import { Component, OnInit, inject, signal } from '@angular/core';
import { TemplateCommitService } from '../services/template-commit.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, catchError, of, switchMap, timer } from 'rxjs';
import {
  PreviewRecord,
  ValidationIssue,
} from '../models/preview-state.model';
import { Exercise } from '../../../models/exercise';
import { ExerciseRecord } from '../../../models/exercise-record';
import { RecordTypes } from '../../../models/recordy-types-enum';
import { AlertService } from '../../../providers/services/alert.service';
import { Router } from '@angular/router';
import { PlayTypes } from '../../../models/play-types-enum';

const DEBOUNCE_TIME = 1000;

@Component({
  selector: 'trh-template-commit',
  templateUrl: './template-commit.component.html',
  standalone: false,
})
export class TemplateCommitComponent implements OnInit {
  readonly RecordTypes = RecordTypes;

  public text: string = '';

  public isValid: boolean = false;
  public playDate?: Date;

  public previewRecords?: PreviewRecord[];
  public validationIssues = signal<ValidationIssue[]>([]);

  private readonly input$ = new Subject<{ text: string; delay: number }>();

  private readonly templateCommitService = inject(TemplateCommitService);
  private readonly alertService = inject(AlertService);
  private readonly router = inject(Router);

  public get isSaveAllowed(): boolean {
    return (
      this.isValid &&
      this.previewRecords !== undefined &&
      this.previewRecords.length > 0
    );
  }

  constructor() {
    this.input$
      .pipe(
        switchMap(({ text, delay }) =>
          (delay ? timer(delay) : of(0)).pipe(
            switchMap(() => this.templateCommitService.previewExerice(text)),
            catchError(() => EMPTY)
          )
        ),
        takeUntilDestroyed()
      )
      .subscribe((response) => {
        this.playDate = response.playDate;
        this.previewRecords = response.records;
        this.validationIssues.set(response.validationIssues!);
        this.isValid = this.validationIssues().length < 1;
      });
  }

  public ngOnInit(): void {
    this.text = this.getInitialDateTemplate(new Date());
    this.playDate = new Date();
  }

  public onInput($event: Event): void {
    this.text = ($event.target as HTMLTextAreaElement).value;
    this.requestTemplateValidation(DEBOUNCE_TIME);
  }

  public onAddClick($event: any): void {
    if (this.isSaveAllowed) {
      const exercise: Exercise = {
        exerciseId: undefined,
        playDate: this.playDate,
        records: this.previewRecords!.map(
          (record) =>
          ({
            ...record,
            recordId: undefined,
          } as ExerciseRecord)
        ),
      };

      this.templateCommitService.saveExercise(exercise).subscribe({
        next: (_) => {
          this.alertService.show(
            'success',
            'Exercise was successfully commited'
          );
          this.router.navigateByUrl('app/list');
        },
      });
    }
  }

  public onTemplateApplied(exercise: Exercise): void {
    for (let record of exercise.records) {
      this.text += this.buildRecordLine(record);
    }

    this.requestTemplateValidation();
  }

  public onRecordApplied(record: ExerciseRecord): void {
    this.text += this.buildRecordLine(record);
    this.requestTemplateValidation();
  }

  private requestTemplateValidation(delay = 0): void {
    this.isValid = false;
    this.input$.next({ text: this.text, delay });
  }

  private getInitialDateTemplate(date: Date): string {
    return `--${new Intl.DateTimeFormat('uk-UA').format(date)}--`;
  }

  private buildRecordLine(record: ExerciseRecord): string {
    const line = this.text.split('\n').length;

    if (record.recordType != RecordTypes.Warmup) {
      return `\n${line}) ${record.playDuration} min: guitar - ${record.author} - ${record.name} ${this.buildPlayType(record.playType!)}`;
    } else {
      const warmUpSongs = record.warmupSongs?.join(', ');
      return `\n${line}) ${record.playDuration} min: warmup - ${warmUpSongs}`;
    }
  }

  private buildPlayType(playType: PlayTypes): string {
    switch (playType) {
      case PlayTypes.Both:
        return '+ solo';
      case PlayTypes.Solo:
        return 'solo';
      case PlayTypes.Rhythm:
      default:
        return '';
    }
  }
}
