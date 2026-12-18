from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_revision_origin_enum import EmployeeRevisionOriginEnum
from ..models.retune_trial_kind_enum import RetuneTrialKindEnum
from ..models.retune_trial_outcome_enum import RetuneTrialOutcomeEnum
from ..models.retune_trial_state_enum import RetuneTrialStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RetuneTrial")

_WIRE_NAMES = camel_names(
    "Id",
    "EmployeeId",
    "Kind",
    "State",
    "RevisionId",
    "RevisionNumber",
    "Origin",
    "SharePercent",
    "WindowMissions",
    "SourceMissionIds",
    "CandidateRuns",
    "CandidatePassed",
    "BaselineRuns",
    "BaselinePassed",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Outcome",
    "BaselineRevisionId",
    "DeadlineUtc",
    "PackId",
    "VoyageId",
    "Summary",
    "StartedByUserId",
    "StartedByEmployeeId",
    "ExecutiveId",
    "LineageId",
    "StoppedByUserId",
    "StoppedByEmployeeId",
    "Reason",
    "FinishedUtc",
)


@_attrs_define
class RetuneTrial:
    """
    Attributes:
        id (str):
        employee_id (str):
        kind (RetuneTrialKindEnum):
        state (RetuneTrialStateEnum):
        revision_id (str):
        revision_number (int):
        origin (EmployeeRevisionOriginEnum):
        share_percent (int):
        window_missions (int):
        source_mission_ids (list[str]):
        candidate_runs (int):
        candidate_passed (int):
        baseline_runs (int):
        baseline_passed (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        outcome (None | RetuneTrialOutcomeEnum | Unset):
        baseline_revision_id (None | str | Unset):
        deadline_utc (datetime.datetime | None | Unset):
        pack_id (None | str | Unset):
        voyage_id (None | str | Unset):
        summary (None | str | Unset):
        started_by_user_id (None | str | Unset):
        started_by_employee_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        stopped_by_user_id (None | str | Unset):
        stopped_by_employee_id (None | str | Unset):
        reason (None | str | Unset):
        finished_utc (datetime.datetime | None | Unset):
    """

    id: str
    employee_id: str
    kind: RetuneTrialKindEnum
    state: RetuneTrialStateEnum
    revision_id: str
    revision_number: int
    origin: EmployeeRevisionOriginEnum
    share_percent: int
    window_missions: int
    source_mission_ids: list[str]
    candidate_runs: int
    candidate_passed: int
    baseline_runs: int
    baseline_passed: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    outcome: None | RetuneTrialOutcomeEnum | Unset = UNSET
    baseline_revision_id: None | str | Unset = UNSET
    deadline_utc: datetime.datetime | None | Unset = UNSET
    pack_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    summary: None | str | Unset = UNSET
    started_by_user_id: None | str | Unset = UNSET
    started_by_employee_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    stopped_by_user_id: None | str | Unset = UNSET
    stopped_by_employee_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    finished_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        employee_id = self.employee_id

        kind = self.kind.value

        state = self.state.value

        revision_id = self.revision_id

        revision_number = self.revision_number

        origin = self.origin.value

        share_percent = self.share_percent

        window_missions = self.window_missions

        source_mission_ids = self.source_mission_ids

        candidate_runs = self.candidate_runs

        candidate_passed = self.candidate_passed

        baseline_runs = self.baseline_runs

        baseline_passed = self.baseline_passed

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        outcome: None | str | Unset
        if isinstance(self.outcome, Unset):
            outcome = UNSET
        elif isinstance(self.outcome, RetuneTrialOutcomeEnum):
            outcome = self.outcome.value
        else:
            outcome = self.outcome

        baseline_revision_id: None | str | Unset
        if isinstance(self.baseline_revision_id, Unset):
            baseline_revision_id = UNSET
        else:
            baseline_revision_id = self.baseline_revision_id

        deadline_utc: None | str | Unset
        if isinstance(self.deadline_utc, Unset):
            deadline_utc = UNSET
        elif isinstance(self.deadline_utc, datetime.datetime):
            deadline_utc = utc_text(self.deadline_utc)
        else:
            deadline_utc = self.deadline_utc

        pack_id: None | str | Unset
        if isinstance(self.pack_id, Unset):
            pack_id = UNSET
        else:
            pack_id = self.pack_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        summary: None | str | Unset
        if isinstance(self.summary, Unset):
            summary = UNSET
        else:
            summary = self.summary

        started_by_user_id: None | str | Unset
        if isinstance(self.started_by_user_id, Unset):
            started_by_user_id = UNSET
        else:
            started_by_user_id = self.started_by_user_id

        started_by_employee_id: None | str | Unset
        if isinstance(self.started_by_employee_id, Unset):
            started_by_employee_id = UNSET
        else:
            started_by_employee_id = self.started_by_employee_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        stopped_by_user_id: None | str | Unset
        if isinstance(self.stopped_by_user_id, Unset):
            stopped_by_user_id = UNSET
        else:
            stopped_by_user_id = self.stopped_by_user_id

        stopped_by_employee_id: None | str | Unset
        if isinstance(self.stopped_by_employee_id, Unset):
            stopped_by_employee_id = UNSET
        else:
            stopped_by_employee_id = self.stopped_by_employee_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        finished_utc: None | str | Unset
        if isinstance(self.finished_utc, Unset):
            finished_utc = UNSET
        elif isinstance(self.finished_utc, datetime.datetime):
            finished_utc = utc_text(self.finished_utc)
        else:
            finished_utc = self.finished_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "EmployeeId": employee_id,
                "Kind": kind,
                "State": state,
                "RevisionId": revision_id,
                "RevisionNumber": revision_number,
                "Origin": origin,
                "SharePercent": share_percent,
                "WindowMissions": window_missions,
                "SourceMissionIds": source_mission_ids,
                "CandidateRuns": candidate_runs,
                "CandidatePassed": candidate_passed,
                "BaselineRuns": baseline_runs,
                "BaselinePassed": baseline_passed,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if outcome is not UNSET:
            field_dict["Outcome"] = outcome
        if baseline_revision_id is not UNSET:
            field_dict["BaselineRevisionId"] = baseline_revision_id
        if deadline_utc is not UNSET:
            field_dict["DeadlineUtc"] = deadline_utc
        if pack_id is not UNSET:
            field_dict["PackId"] = pack_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if summary is not UNSET:
            field_dict["Summary"] = summary
        if started_by_user_id is not UNSET:
            field_dict["StartedByUserId"] = started_by_user_id
        if started_by_employee_id is not UNSET:
            field_dict["StartedByEmployeeId"] = started_by_employee_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if stopped_by_user_id is not UNSET:
            field_dict["StoppedByUserId"] = stopped_by_user_id
        if stopped_by_employee_id is not UNSET:
            field_dict["StoppedByEmployeeId"] = stopped_by_employee_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if finished_utc is not UNSET:
            field_dict["FinishedUtc"] = finished_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        employee_id = d.pop("EmployeeId")

        kind = RetuneTrialKindEnum(d.pop("Kind"))

        state = RetuneTrialStateEnum(d.pop("State"))

        revision_id = d.pop("RevisionId")

        revision_number = d.pop("RevisionNumber")

        origin = EmployeeRevisionOriginEnum(d.pop("Origin"))

        share_percent = d.pop("SharePercent")

        window_missions = d.pop("WindowMissions")

        source_mission_ids = cast(list[str], d.pop("SourceMissionIds"))

        candidate_runs = d.pop("CandidateRuns")

        candidate_passed = d.pop("CandidatePassed")

        baseline_runs = d.pop("BaselineRuns")

        baseline_passed = d.pop("BaselinePassed")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_outcome(data: object) -> None | RetuneTrialOutcomeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                outcome_type_0 = RetuneTrialOutcomeEnum(data)

                return outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetuneTrialOutcomeEnum | Unset, data)

        outcome = _parse_outcome(d.pop("Outcome", UNSET))

        def _parse_baseline_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        baseline_revision_id = _parse_baseline_revision_id(d.pop("BaselineRevisionId", UNSET))

        def _parse_deadline_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                deadline_utc_type_0 = datetime.datetime.fromisoformat(data)

                return deadline_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        deadline_utc = _parse_deadline_utc(d.pop("DeadlineUtc", UNSET))

        def _parse_pack_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pack_id = _parse_pack_id(d.pop("PackId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_summary(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        summary = _parse_summary(d.pop("Summary", UNSET))

        def _parse_started_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        started_by_user_id = _parse_started_by_user_id(d.pop("StartedByUserId", UNSET))

        def _parse_started_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        started_by_employee_id = _parse_started_by_employee_id(d.pop("StartedByEmployeeId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_stopped_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stopped_by_user_id = _parse_stopped_by_user_id(d.pop("StoppedByUserId", UNSET))

        def _parse_stopped_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stopped_by_employee_id = _parse_stopped_by_employee_id(d.pop("StoppedByEmployeeId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_finished_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                finished_utc_type_0 = datetime.datetime.fromisoformat(data)

                return finished_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        finished_utc = _parse_finished_utc(d.pop("FinishedUtc", UNSET))

        retune_trial = cls(
            id=id,
            employee_id=employee_id,
            kind=kind,
            state=state,
            revision_id=revision_id,
            revision_number=revision_number,
            origin=origin,
            share_percent=share_percent,
            window_missions=window_missions,
            source_mission_ids=source_mission_ids,
            candidate_runs=candidate_runs,
            candidate_passed=candidate_passed,
            baseline_runs=baseline_runs,
            baseline_passed=baseline_passed,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            outcome=outcome,
            baseline_revision_id=baseline_revision_id,
            deadline_utc=deadline_utc,
            pack_id=pack_id,
            voyage_id=voyage_id,
            summary=summary,
            started_by_user_id=started_by_user_id,
            started_by_employee_id=started_by_employee_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            stopped_by_user_id=stopped_by_user_id,
            stopped_by_employee_id=stopped_by_employee_id,
            reason=reason,
            finished_utc=finished_utc,
        )

        retune_trial.additional_properties = d
        return retune_trial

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
