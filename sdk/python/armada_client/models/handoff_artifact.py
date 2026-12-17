from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.handoff_finding import HandoffFinding
    from ..models.stage_check_result import StageCheckResult


T = TypeVar("T", bound="HandoffArtifact")

_WIRE_NAMES = camel_names(
    "Id",
    "SchemaVersion",
    "MissionId",
    "Attempt",
    "ReworkRound",
    "Findings",
    "AcceptanceCriteria",
    "RequiredActions",
    "CheckResults",
    "CommitReferences",
    "CompletionLines",
    "OutputLength",
    "OutputComplete",
    "DiffLength",
    "DiffComplete",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VoyageId",
    "VesselId",
    "StageOutcomeId",
    "AttemptId",
    "EmployeeName",
    "EmployeeId",
    "CaptainId",
    "CaptainName",
    "Verdict",
    "BranchName",
    "CommitHash",
    "Output",
    "Diff",
    "DiffPointer",
)


@_attrs_define
class HandoffArtifact:
    """
    Attributes:
        id (str):
        schema_version (int):
        mission_id (str):
        attempt (int):
        rework_round (int):
        findings (list[HandoffFinding]):
        acceptance_criteria (list[str]):
        required_actions (list[str]):
        check_results (list[StageCheckResult]):
        commit_references (list[str]):
        completion_lines (list[str]):
        output_length (int):
        output_complete (bool):
        diff_length (int):
        diff_complete (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        stage_outcome_id (None | str | Unset):
        attempt_id (None | str | Unset):
        employee_name (None | str | Unset):
        employee_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        verdict (None | str | Unset):
        branch_name (None | str | Unset):
        commit_hash (None | str | Unset):
        output (None | str | Unset):
        diff (None | str | Unset):
        diff_pointer (None | str | Unset):
    """

    id: str
    schema_version: int
    mission_id: str
    attempt: int
    rework_round: int
    findings: list[HandoffFinding]
    acceptance_criteria: list[str]
    required_actions: list[str]
    check_results: list[StageCheckResult]
    commit_references: list[str]
    completion_lines: list[str]
    output_length: int
    output_complete: bool
    diff_length: int
    diff_complete: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    stage_outcome_id: None | str | Unset = UNSET
    attempt_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    verdict: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    output: None | str | Unset = UNSET
    diff: None | str | Unset = UNSET
    diff_pointer: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        schema_version = self.schema_version

        mission_id = self.mission_id

        attempt = self.attempt

        rework_round = self.rework_round

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        acceptance_criteria = self.acceptance_criteria

        required_actions = self.required_actions

        check_results = []
        for check_results_item_data in self.check_results:
            check_results_item = check_results_item_data.to_dict()
            check_results.append(check_results_item)

        commit_references = self.commit_references

        completion_lines = self.completion_lines

        output_length = self.output_length

        output_complete = self.output_complete

        diff_length = self.diff_length

        diff_complete = self.diff_complete

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        stage_outcome_id: None | str | Unset
        if isinstance(self.stage_outcome_id, Unset):
            stage_outcome_id = UNSET
        else:
            stage_outcome_id = self.stage_outcome_id

        attempt_id: None | str | Unset
        if isinstance(self.attempt_id, Unset):
            attempt_id = UNSET
        else:
            attempt_id = self.attempt_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        verdict: None | str | Unset
        if isinstance(self.verdict, Unset):
            verdict = UNSET
        else:
            verdict = self.verdict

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

        output: None | str | Unset
        if isinstance(self.output, Unset):
            output = UNSET
        else:
            output = self.output

        diff: None | str | Unset
        if isinstance(self.diff, Unset):
            diff = UNSET
        else:
            diff = self.diff

        diff_pointer: None | str | Unset
        if isinstance(self.diff_pointer, Unset):
            diff_pointer = UNSET
        else:
            diff_pointer = self.diff_pointer

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "SchemaVersion": schema_version,
                "MissionId": mission_id,
                "Attempt": attempt,
                "ReworkRound": rework_round,
                "Findings": findings,
                "AcceptanceCriteria": acceptance_criteria,
                "RequiredActions": required_actions,
                "CheckResults": check_results,
                "CommitReferences": commit_references,
                "CompletionLines": completion_lines,
                "OutputLength": output_length,
                "OutputComplete": output_complete,
                "DiffLength": diff_length,
                "DiffComplete": diff_complete,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if stage_outcome_id is not UNSET:
            field_dict["StageOutcomeId"] = stage_outcome_id
        if attempt_id is not UNSET:
            field_dict["AttemptId"] = attempt_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if verdict is not UNSET:
            field_dict["Verdict"] = verdict
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if output is not UNSET:
            field_dict["Output"] = output
        if diff is not UNSET:
            field_dict["Diff"] = diff
        if diff_pointer is not UNSET:
            field_dict["DiffPointer"] = diff_pointer

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.handoff_finding import HandoffFinding  # noqa: PLC0415
        from ..models.stage_check_result import StageCheckResult  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        schema_version = d.pop("SchemaVersion")

        mission_id = d.pop("MissionId")

        attempt = d.pop("Attempt")

        rework_round = d.pop("ReworkRound")

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = HandoffFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        acceptance_criteria = cast(list[str], d.pop("AcceptanceCriteria"))

        required_actions = cast(list[str], d.pop("RequiredActions"))

        check_results = []
        _check_results = d.pop("CheckResults")
        for check_results_item_data in _check_results:
            check_results_item = StageCheckResult.from_dict(check_results_item_data)

            check_results.append(check_results_item)

        commit_references = cast(list[str], d.pop("CommitReferences"))

        completion_lines = cast(list[str], d.pop("CompletionLines"))

        output_length = d.pop("OutputLength")

        output_complete = d.pop("OutputComplete")

        diff_length = d.pop("DiffLength")

        diff_complete = d.pop("DiffComplete")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_stage_outcome_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        stage_outcome_id = _parse_stage_outcome_id(d.pop("StageOutcomeId", UNSET))

        def _parse_attempt_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        attempt_id = _parse_attempt_id(d.pop("AttemptId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verdict = _parse_verdict(d.pop("Verdict", UNSET))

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

        def _parse_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output = _parse_output(d.pop("Output", UNSET))

        def _parse_diff(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        diff = _parse_diff(d.pop("Diff", UNSET))

        def _parse_diff_pointer(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        diff_pointer = _parse_diff_pointer(d.pop("DiffPointer", UNSET))

        handoff_artifact = cls(
            id=id,
            schema_version=schema_version,
            mission_id=mission_id,
            attempt=attempt,
            rework_round=rework_round,
            findings=findings,
            acceptance_criteria=acceptance_criteria,
            required_actions=required_actions,
            check_results=check_results,
            commit_references=commit_references,
            completion_lines=completion_lines,
            output_length=output_length,
            output_complete=output_complete,
            diff_length=diff_length,
            diff_complete=diff_complete,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            stage_outcome_id=stage_outcome_id,
            attempt_id=attempt_id,
            employee_name=employee_name,
            employee_id=employee_id,
            captain_id=captain_id,
            captain_name=captain_name,
            verdict=verdict,
            branch_name=branch_name,
            commit_hash=commit_hash,
            output=output,
            diff=diff,
            diff_pointer=diff_pointer,
        )

        handoff_artifact.additional_properties = d
        return handoff_artifact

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
