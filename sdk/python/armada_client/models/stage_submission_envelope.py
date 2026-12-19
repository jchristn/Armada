from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.stage_submission_kind_enum import StageSubmissionKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.architect_plan import ArchitectPlan
    from ..models.stage_release_submission import StageReleaseSubmission
    from ..models.stage_report_submission import StageReportSubmission
    from ..models.stage_result_submission import StageResultSubmission
    from ..models.stage_triage_submission import StageTriageSubmission
    from ..models.stage_verdict_submission import StageVerdictSubmission


T = TypeVar("T", bound="StageSubmissionEnvelope")

_WIRE_NAMES = camel_names(
    "kind",
    "plan",
    "verdict",
    "result",
    "report",
    "triage",
    "release",
)


@_attrs_define
class StageSubmissionEnvelope:
    """
    Attributes:
        kind (StageSubmissionKindEnum):
        plan (ArchitectPlan | None | Unset):
        verdict (None | StageVerdictSubmission | Unset):
        result (None | StageResultSubmission | Unset):
        report (None | StageReportSubmission | Unset):
        triage (None | StageTriageSubmission | Unset):
        release (None | StageReleaseSubmission | Unset):
    """

    kind: StageSubmissionKindEnum
    plan: ArchitectPlan | None | Unset = UNSET
    verdict: None | StageVerdictSubmission | Unset = UNSET
    result: None | StageResultSubmission | Unset = UNSET
    report: None | StageReportSubmission | Unset = UNSET
    triage: None | StageTriageSubmission | Unset = UNSET
    release: None | StageReleaseSubmission | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.architect_plan import ArchitectPlan  # noqa: PLC0415
        from ..models.stage_release_submission import StageReleaseSubmission  # noqa: PLC0415
        from ..models.stage_report_submission import StageReportSubmission  # noqa: PLC0415
        from ..models.stage_result_submission import StageResultSubmission  # noqa: PLC0415
        from ..models.stage_triage_submission import StageTriageSubmission  # noqa: PLC0415
        from ..models.stage_verdict_submission import StageVerdictSubmission  # noqa: PLC0415

        kind = self.kind.value

        plan: dict[str, Any] | None | Unset
        if isinstance(self.plan, Unset):
            plan = UNSET
        elif isinstance(self.plan, ArchitectPlan):
            plan = self.plan.to_dict()
        else:
            plan = self.plan

        verdict: dict[str, Any] | None | Unset
        if isinstance(self.verdict, Unset):
            verdict = UNSET
        elif isinstance(self.verdict, StageVerdictSubmission):
            verdict = self.verdict.to_dict()
        else:
            verdict = self.verdict

        result: dict[str, Any] | None | Unset
        if isinstance(self.result, Unset):
            result = UNSET
        elif isinstance(self.result, StageResultSubmission):
            result = self.result.to_dict()
        else:
            result = self.result

        report: dict[str, Any] | None | Unset
        if isinstance(self.report, Unset):
            report = UNSET
        elif isinstance(self.report, StageReportSubmission):
            report = self.report.to_dict()
        else:
            report = self.report

        triage: dict[str, Any] | None | Unset
        if isinstance(self.triage, Unset):
            triage = UNSET
        elif isinstance(self.triage, StageTriageSubmission):
            triage = self.triage.to_dict()
        else:
            triage = self.triage

        release: dict[str, Any] | None | Unset
        if isinstance(self.release, Unset):
            release = UNSET
        elif isinstance(self.release, StageReleaseSubmission):
            release = self.release.to_dict()
        else:
            release = self.release

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "kind": kind,
            }
        )
        if plan is not UNSET:
            field_dict["plan"] = plan
        if verdict is not UNSET:
            field_dict["verdict"] = verdict
        if result is not UNSET:
            field_dict["result"] = result
        if report is not UNSET:
            field_dict["report"] = report
        if triage is not UNSET:
            field_dict["triage"] = triage
        if release is not UNSET:
            field_dict["release"] = release

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.architect_plan import ArchitectPlan  # noqa: PLC0415
        from ..models.stage_release_submission import StageReleaseSubmission  # noqa: PLC0415
        from ..models.stage_report_submission import StageReportSubmission  # noqa: PLC0415
        from ..models.stage_result_submission import StageResultSubmission  # noqa: PLC0415
        from ..models.stage_triage_submission import StageTriageSubmission  # noqa: PLC0415
        from ..models.stage_verdict_submission import StageVerdictSubmission  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = StageSubmissionKindEnum(d.pop("kind"))

        def _parse_plan(data: object) -> ArchitectPlan | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                plan_type_0 = ArchitectPlan.from_dict(data)

                return plan_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ArchitectPlan | None | Unset, data)

        plan = _parse_plan(d.pop("plan", UNSET))

        def _parse_verdict(data: object) -> None | StageVerdictSubmission | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                verdict_type_0 = StageVerdictSubmission.from_dict(data)

                return verdict_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageVerdictSubmission | Unset, data)

        verdict = _parse_verdict(d.pop("verdict", UNSET))

        def _parse_result(data: object) -> None | StageResultSubmission | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                result_type_0 = StageResultSubmission.from_dict(data)

                return result_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageResultSubmission | Unset, data)

        result = _parse_result(d.pop("result", UNSET))

        def _parse_report(data: object) -> None | StageReportSubmission | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                report_type_0 = StageReportSubmission.from_dict(data)

                return report_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageReportSubmission | Unset, data)

        report = _parse_report(d.pop("report", UNSET))

        def _parse_triage(data: object) -> None | StageTriageSubmission | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                triage_type_0 = StageTriageSubmission.from_dict(data)

                return triage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageTriageSubmission | Unset, data)

        triage = _parse_triage(d.pop("triage", UNSET))

        def _parse_release(data: object) -> None | StageReleaseSubmission | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                release_type_0 = StageReleaseSubmission.from_dict(data)

                return release_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageReleaseSubmission | Unset, data)

        release = _parse_release(d.pop("release", UNSET))

        stage_submission_envelope = cls(
            kind=kind,
            plan=plan,
            verdict=verdict,
            result=result,
            report=report,
            triage=triage,
            release=release,
        )

        stage_submission_envelope.additional_properties = d
        return stage_submission_envelope

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
