import { useCallback, useEffect, useState } from "react";
import {
  answerSitting,
  getAssessment,
  openSittingPanel,
  sealSitting,
  startSitting,
  type AssessmentSummary,
  type OpenSitting,
  type SealedSkill,
  type SittingItem,
  type SkillGap,
} from "./api";
import { PageHead } from "./frame";
import { useTitle } from "./ui";

/**
 * The employee sitting. ADR-016: the page sends which option was picked, by
 * id, and nothing else. It never learns which option is right, and after an
 * answer it says only that the answer was saved (open question A7).
 */
export function Sitting() {
  useTitle("Assessment");
  const [summary, setSummary] = useState<AssessmentSummary | null>(null);
  const [open, setOpen] = useState<OpenSitting | null>(null);
  const [choiceId, setChoiceId] = useState<string | null>(null);
  const [responseBody, setResponseBody] = useState("");
  const [gap, setGap] = useState<SkillGap[] | null>(null);
  const [sealed, setSealed] = useState<SealedSkill[] | null>(null);
  const [problem, setProblem] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  const load = useCallback(async () => {
    try {
      const next = await getAssessment();
      setSummary(next);
      if (next.gap.length > 0) setGap(next.gap);
      setProblem(null);
    } catch (error) {
      setProblem(error instanceof Error ? error.message : "The assessment could not be loaded.");
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const shownGap = gap ?? (summary && summary.gap.length > 0 ? summary.gap : null);

  function show(next: OpenSitting) {
    setOpen(next);
    setChoiceId(null);
    setResponseBody("");
    setProblem(null);
  }

  return (
    <section className="sitting" data-screen="sitting">
      <PageHead
        eyebrow="Employee · Assessment"
        title="Your assessment"
        lede="Each answer decides how hard the next question is. The level is worked out on the server from your answers, and an area whose answers point in different directions is reported as not measured, not as a low score."
      />
      {problem ? (
        <p className="gate-alert" role="alert">
          {problem}
          <button type="button" className="team-retry" onClick={() => void load()}>Try again</button>
        </p>
      ) : null}
      {sealed ? <SealedList skills={sealed} /> : null}
      {shownGap ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>Sealed gap</h2>
              <p className="card-note">From the sealed result</p>
            </div>
          </header>
          <GapList gap={shownGap} />
        </article>
      ) : null}
      {!shownGap && summary && !summary.wave ? <p className="empty-note">No assessment wave is open for you.</p> : null}
      {!shownGap && summary?.wave && !open ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>{summary.wave.profileName}</h2>
              <p className="card-note">{summary.wave.population} admitted on this wave · about 30 minutes of working time · you can stop and come back</p>
            </div>
          </header>
          <button
            type="button"
            className="draft-publish"
            disabled={pending}
            onClick={() => {
              setPending(true);
              void startSitting(summary.wave!.waveId)
                .then(show)
                .catch((error: unknown) => {
                  setProblem(error instanceof Error ? error.message : "The sitting could not be opened.");
                })
                .finally(() => setPending(false));
            }}
          >
            Start or continue assessment
          </button>
        </article>
      ) : null}
      {!shownGap && open?.notice ? <p className="sit-note" role="status">{open.notice}</p> : null}
      {!shownGap && open?.item ? (
        <ItemForm
          key={open.item.itemId}
          open={open}
          item={open.item}
          choiceId={choiceId}
          responseBody={responseBody}
          pending={pending}
          onChoice={setChoiceId}
          onResponse={setResponseBody}
          onProblem={setProblem}
          onPanel={(panelId, body, opensLeft) =>
            setOpen((current) =>
              current?.item
                ? {
                    ...current,
                    item: {
                      ...current.item,
                      opensLeft,
                      panels: current.item.panels.map((panel) => (panel.panelId === panelId ? { ...panel, body } : panel)),
                    },
                  }
                : current,
            )
          }
          onSubmit={() => {
            const item = open.item!;
            if (item.freeText ? responseBody.trim().length === 0 : choiceId === null) return;
            setPending(true);
            void answerSitting({
              token: open.token,
              sittingId: open.sittingId,
              itemId: item.itemId,
              choiceId: item.freeText ? undefined : choiceId ?? undefined,
              responseBody: item.freeText ? responseBody.trim() : undefined,
            })
              .then(show)
              .catch((error: unknown) => {
                setProblem(error instanceof Error ? error.message : "That answer was not saved.");
              })
              .finally(() => setPending(false));
          }}
        />
      ) : null}
      {!shownGap && open?.readyToSeal ? (
        <article className="surface-card">
          <header>
            <div>
              <h2>All areas are finished</h2>
              <p className="card-note">Sealing records your levels. It cannot be changed afterwards.</p>
            </div>
          </header>
          <button
            type="button"
            className="draft-publish"
            disabled={pending}
            onClick={() => {
              setPending(true);
              void sealSitting({ token: open.token, sittingId: open.sittingId })
                .then((next) => {
                  setGap(next.gap);
                  setSealed(next.skills);
                  setOpen(null);
                  setProblem(null);
                })
                .catch((error: unknown) => {
                  setProblem(error instanceof Error ? error.message : "The result could not be sealed.");
                })
                .finally(() => setPending(false));
            }}
          >
            Seal result
          </button>
        </article>
      ) : null}
    </section>
  );
}

function useCountdown(seconds: number, resetKey: string): number {
  const [left, setLeft] = useState(seconds);
  useEffect(() => {
    setLeft(seconds);
    const started = Date.now();
    const timer = window.setInterval(() => {
      setLeft(Math.max(0, seconds - Math.floor((Date.now() - started) / 1000)));
    }, 1000);
    return () => window.clearInterval(timer);
  }, [seconds, resetKey]);
  return left;
}

function clock(seconds: number): string {
  const minutes = Math.floor(seconds / 60);
  const rest = seconds % 60;
  return `${minutes}:${rest.toString().padStart(2, "0")}`;
}

function ItemForm({
  open,
  item,
  choiceId,
  responseBody,
  pending,
  onChoice,
  onResponse,
  onProblem,
  onPanel,
  onSubmit,
}: {
  open: OpenSitting;
  item: SittingItem;
  choiceId: string | null;
  responseBody: string;
  pending: boolean;
  onChoice: (choiceId: string) => void;
  onResponse: (value: string) => void;
  onProblem: (message: string | null) => void;
  onPanel: (panelId: string, body: string, opensLeft: number) => void;
  onSubmit: () => void;
}) {
  const left = useCountdown(item.secondsLeft, item.itemId);
  const sittingLeft = useCountdown(open.progress?.sittingSecondsLeft ?? 0, item.itemId);
  const [opening, setOpening] = useState<string | null>(null);
  const handsOn = item.format === "hands_on";
  const progress = open.progress;
  const letters = "ABCDEFGH";

  return (
    <form
      className="sit2"
      data-format={item.format}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <div className="sit2-head">
        <div>
          <span className="sit2-eyebrow">
            Area {progress?.skillNumber ?? 1} of {progress?.skillCount ?? 1} · question {progress?.itemNumber ?? 1}
          </span>
          <b>{item.skillName}</b>
        </div>
        <div className="sit2-time" aria-live="polite">
          <u className={left <= 30 ? "late" : ""}>{clock(left)}</u>
          <span>this question · {clock(sittingLeft)} left in the sitting</span>
        </div>
      </div>
      <div className="sit2-box">
        <div className="sit2-top">
          <b>{handsOn ? "Hands-on" : "Scenario"}</b>
          {item.panels.length > 0 ? (
            <span>
              {handsOn ? "Commands" : "Evidence"}: you may open {item.openLimit} · {item.opensLeft} left
            </span>
          ) : null}
        </div>
        <p className="sit2-stem">{item.prompt}</p>
        {item.screen ? <pre className={handsOn ? "sit2-screen term" : "sit2-screen"}>{item.screen}</pre> : null}
        {item.panels.length > 0 ? (
          <div className="sit2-panels">
            {item.panels.map((panel) => (
              <div key={panel.panelId} className={panel.body !== null ? "sit2-panel opened" : "sit2-panel"}>
                <button
                  type="button"
                  className={handsOn ? "sit2-cmd" : "sit2-ev"}
                  disabled={panel.body !== null || item.opensLeft === 0 || opening !== null || pending}
                  onClick={() => {
                    setOpening(panel.panelId);
                    void openSittingPanel({ token: open.token, sittingId: open.sittingId, panelId: panel.panelId })
                      .then((opened) => {
                        onPanel(opened.panelId, opened.body, opened.opensLeft);
                        onProblem(null);
                      })
                      .catch((error: unknown) => onProblem(error instanceof Error ? error.message : "That panel could not be opened."))
                      .finally(() => setOpening(null));
                  }}
                >
                  {handsOn ? <span className="prompt">$ </span> : null}
                  {panel.title}
                </button>
                {panel.body !== null ? <pre className={handsOn ? "term" : ""}>{panel.body}</pre> : null}
              </div>
            ))}
          </div>
        ) : null}
        {item.freeText ? (
          <label className="sit2-free">
            Your answer
            <textarea value={responseBody} onChange={(event) => onResponse(event.target.value)} required />
          </label>
        ) : (
          <fieldset className="sit2-opts">
            <legend className="sr">Choose an answer</legend>
            {item.choices.map((choice, index) => (
              <label key={choice.choiceId} className={choiceId === choice.choiceId ? "sit2-opt picked" : "sit2-opt"}>
                <input type="radio" name="response" checked={choiceId === choice.choiceId} onChange={() => onChoice(choice.choiceId)} />
                <i>{letters[index] ?? index + 1}</i>
                <span>{choice.label}</span>
              </label>
            ))}
          </fieldset>
        )}
        <div className="sit2-foot">
          <span>Your answer is final once saved. The page does not show whether it was right.</span>
          <button type="submit" className="draft-publish" disabled={pending || (item.freeText ? responseBody.trim().length === 0 : choiceId === null)}>
            Save answer
          </button>
        </div>
      </div>
    </form>
  );
}

function SealedList({ skills }: { skills: SealedSkill[] }) {
  return (
    <article className="surface-card">
      <header>
        <div>
          <h2>Sealed levels</h2>
          <p className="card-note">Worked out on the server from your answers</p>
        </div>
      </header>
      <ul className="gap-list">
        {skills.map((skill) => (
          <li key={skill.skillCode}>
            <b>{skill.skillName}</b>
            <span>
              {skill.measured && skill.estimate !== null
                ? `Level ${skill.estimate.toFixed(1)} · ${skill.itemsUsed} questions`
                : `Not measured · ${skill.itemsUsed} questions — the answers pointed in different directions or time ran out`}
            </span>
          </li>
        ))}
      </ul>
    </article>
  );
}

function GapList({ gap }: { gap: SkillGap[] }) {
  return (
    <div>
      <ul className="gap-list">
        {gap.map((skill) => (
          <li key={skill.skillName}>
            <b>{skill.skillName}</b>
            <span>{skill.currentName || "Not measured"} · target {skill.targetName}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
