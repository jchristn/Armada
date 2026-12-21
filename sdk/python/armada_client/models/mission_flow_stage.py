from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..models.stage_submission_kind_enum import StageSubmissionKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.mission_flow_diff import MissionFlowDiff
    from ..models.mission_flow_run import MissionFlowRun
    from ..models.mission_flow_usage import MissionFlowUsage


T = TypeVar("T", bound="MissionFlowStage")

_WIRE_NAMES = camel_names(
    "MissionId",
    "Title",
    "Status",
    "ReworkRound",
    "ReworkTieredUp",
    "TierUpCount",
    "CreatedUtc",
    "LandingHeld",
    "Runs",
    "RunCount",
    "ArtifactCount",
    "EmployeeId",
    "EmployeeName",
    "Duty",
    "DependsOnMissionId",
    "RescueOfMissionId",
    "StartedUtc",
    "CompletedUtc",
    "BranchName",
    "CommitHash",
    "PrUrl",
    "FailureReason",
    "FailureKind",
    "BlackBoxEntryId",
    "Usage",
    "Diff",
    "SubmissionKind",
    "SubmissionSummary",
    "Verdict",
    "FindingCount",
    "PlanMissionCount",
)


@_attrs_define
class MissionFlowStage:
    """
    Attributes:
        mission_id (str):
        title (str):
        status (MissionStatusEnum):
        rework_round (int):
        rework_tiered_up (bool):
        tier_up_count (int):
        created_utc (datetime.datetime):
        landing_held (bool):
        runs (list[MissionFlowRun]):
        run_count (int):
        artifact_count (int):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        duty (DutyEnum | None | Unset):
        depends_on_mission_id (None | str | Unset):
        rescue_of_mission_id (None | str | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        branch_name (None | str | Unset):
        commit_hash (None | str | Unset):
        pr_url (None | str | Unset):
        failure_reason (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        black_box_entry_id (None | str | Unset):
        usage (MissionFlowUsage | None | Unset):
        diff (MissionFlowDiff | None | Unset):
        submission_kind (None | StageSubmissionKindEnum | Unset):
        submission_summary (None | str | Unset):
        verdict (None | str | Unset):
        finding_count (int | None | Unset):
        plan_mission_count (int | None | Unset):
    """

    mission_id: str
    title: str
    status: MissionStatusEnum
    rework_round: int
    rework_tiered_up: bool
    tier_up_count: int
    created_utc: datetime.datetime
    landing_held: bool
    runs: list[MissionFlowRun]
    run_count: int
    artifact_count: int
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    rescue_of_mission_id: None | str | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    pr_url: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    black_box_entry_id: None | str | Unset = UNSET
    usage: MissionFlowUsage | None | Unset = UNSET
    diff: MissionFlowDiff | None | Unset = UNSET
    submission_kind: None | StageSubmissionKindEnum | Unset = UNSET
    submission_summary: None | str | Unset = UNSET
    verdict: None | str | Unset = UNSET
    finding_count: int | None | Unset = UNSET
    plan_mission_count: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.mission_flow_diff import MissionFlowDiff  # noqa: PLC0415
        from ..models.mission_flow_usage import MissionFlowUsage  # noqa: PLC0415

        mission_id = self.mission_id

        title = self.title

        status = self.status.value

        rework_round = self.rework_round

        rework_tiered_up = self.rework_tiered_up

        tier_up_count = self.tier_up_count

        created_utc = utc_text(self.created_utc)

        landing_held = self.landing_held

        runs = []
        for runs_item_data in self.runs:
            runs_item = runs_item_data.to_dict()
            runs.append(runs_item)

        run_count = self.run_count

        artifact_count = self.artifact_count

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        rescue_of_mission_id: None | str | Unset
        if isinstance(self.rescue_of_mission_id, Unset):
            rescue_of_mission_id = UNSET
        else:
            rescue_of_mission_id = self.rescue_of_mission_id

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        pr_url: None | str | Unset
        if isinstance(self.pr_url, Unset):
            pr_url = UNSET
        else:
            pr_url = self.pr_url

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        black_box_entry_id: None | str | Unset
        if isinstance(self.black_box_entry_id, Unset):
            black_box_entry_id = UNSET
        else:
            black_box_entry_id = self.black_box_entry_id

        usage: dict[str, Any] | None | Unset
        if isinstance(self.usage, Unset):
            usage = UNSET
        elif isinstance(self.usage, MissionFlowUsage):
            usage = self.usage.to_dict()
        else:
            usage = self.usage

        diff: dict[str, Any] | None | Unset
        if isinstance(self.diff, Unset):
            diff = UNSET
        elif isinstance(self.diff, MissionFlowDiff):
            diff = self.diff.to_dict()
        else:
            diff = self.diff

        submission_kind: None | str | Unset
        if isinstance(self.submission_kind, Unset):
            submission_kind = UNSET
        elif isinstance(self.submission_kind, StageSubmissionKindEnum):
            submission_kind = self.submission_kind.value
        else:
            submission_kind = self.submission_kind

        submission_summary: None | str | Unset
        if isinstance(self.submission_summary, Unset):
            submission_summary = UNSET
        else:
            submission_summary = self.submission_summary

        verdict: None | str | Unset
        if isinstance(self.verdict, Unset):
            verdict = UNSET
        else:
            verdict = self.verdict

        finding_count: int | None | Unset
        if isinstance(self.finding_count, Unset):
            finding_count = UNSET
        else:
            finding_count = self.finding_count

        plan_mission_count: int | None | Unset
        if isinstance(self.plan_mission_count, Unset):
            plan_mission_count = UNSET
        else:
            plan_mission_count = self.plan_mission_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MissionId": mission_id,
                "Title": title,
                "Status": status,
                "ReworkRound": rework_round,
                "ReworkTieredUp": rework_tiered_up,
                "TierUpCount": tier_up_count,
                "CreatedUtc": created_utc,
                "LandingHeld": landing_held,
                "Runs": runs,
                "RunCount": run_count,
                "ArtifactCount": artifact_count,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id
        if rescue_of_mission_id is not UNSET:
            field_dict["RescueOfMissionId"] = rescue_of_mission_id
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if pr_url is not UNSET:
            field_dict["PrUrl"] = pr_url
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if black_box_entry_id is not UNSET:
            field_dict["BlackBoxEntryId"] = black_box_entry_id
        if usage is not UNSET:
            field_dict["Usage"] = usage
        if diff is not UNSET:
            field_dict["Diff"] = diff
        if submission_kind is not UNSET:
            field_dict["SubmissionKind"] = submission_kind
        if submission_summary is not UNSET:
            field_dict["SubmissionSummary"] = submission_summary
        if verdict is not UNSET:
            field_dict["Verdict"] = verdict
        if finding_count is not UNSET:
            field_dict["FindingCount"] = finding_count
        if plan_mission_count is not UNSET:
            field_dict["PlanMissionCount"] = plan_mission_count

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_flow_diff import MissionFlowDiff  # noqa: PLC0415
        from ..models.mission_flow_run import MissionFlowRun  # noqa: PLC0415
        from ..models.mission_flow_usage import MissionFlowUsage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        mission_id = d.pop("MissionId")

        title = d.pop("Title")

        status = MissionStatusEnum(d.pop("Status"))

        rework_round = d.pop("ReworkRound")

        rework_tiered_up = d.pop("ReworkTieredUp")

        tier_up_count = d.pop("TierUpCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        landing_held = d.pop("LandingHeld")

        runs = []
        _runs = d.pop("Runs")
        for runs_item_data in _runs:
            runs_item = MissionFlowRun.from_dict(runs_item_data)

            runs.append(runs_item)

        run_count = d.pop("RunCount")

        artifact_count = d.pop("ArtifactCount")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        def _parse_rescue_of_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rescue_of_mission_id = _parse_rescue_of_mission_id(d.pop("RescueOfMissionId", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_pr_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pr_url = _parse_pr_url(d.pop("PrUrl", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_black_box_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        black_box_entry_id = _parse_black_box_entry_id(d.pop("BlackBoxEntryId", UNSET))

        def _parse_usage(data: object) -> MissionFlowUsage | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                usage_type_0 = MissionFlowUsage.from_dict(data)

                return usage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFlowUsage | None | Unset, data)

        usage = _parse_usage(d.pop("Usage", UNSET))

        def _parse_diff(data: object) -> MissionFlowDiff | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                diff_type_0 = MissionFlowDiff.from_dict(data)

                return diff_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFlowDiff | None | Unset, data)

        diff = _parse_diff(d.pop("Diff", UNSET))

        def _parse_submission_kind(data: object) -> None | StageSubmissionKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                submission_kind_type_0 = StageSubmissionKindEnum(data)

                return submission_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageSubmissionKindEnum | Unset, data)

        submission_kind = _parse_submission_kind(d.pop("SubmissionKind", UNSET))

        def _parse_submission_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        submission_summary = _parse_submission_summary(d.pop("SubmissionSummary", UNSET))

        def _parse_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verdict = _parse_verdict(d.pop("Verdict", UNSET))

        def _parse_finding_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        finding_count = _parse_finding_count(d.pop("FindingCount", UNSET))

        def _parse_plan_mission_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        plan_mission_count = _parse_plan_mission_count(d.pop("PlanMissionCount", UNSET))

        mission_flow_stage = cls(
            mission_id=mission_id,
            title=title,
            status=status,
            rework_round=rework_round,
            rework_tiered_up=rework_tiered_up,
            tier_up_count=tier_up_count,
            created_utc=created_utc,
            landing_held=landing_held,
            runs=runs,
            run_count=run_count,
            artifact_count=artifact_count,
            employee_id=employee_id,
            employee_name=employee_name,
            duty=duty,
            depends_on_mission_id=depends_on_mission_id,
            rescue_of_mission_id=rescue_of_mission_id,
            started_utc=started_utc,
            completed_utc=completed_utc,
            branch_name=branch_name,
            commit_hash=commit_hash,
            pr_url=pr_url,
            failure_reason=failure_reason,
            failure_kind=failure_kind,
            black_box_entry_id=black_box_entry_id,
            usage=usage,
            diff=diff,
            submission_kind=submission_kind,
            submission_summary=submission_summary,
            verdict=verdict,
            finding_count=finding_count,
            plan_mission_count=plan_mission_count,
        )

        mission_flow_stage.additional_properties = d
        return mission_flow_stage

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
