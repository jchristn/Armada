from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.finding_disposition_enum import FindingDispositionEnum
from ..models.finding_state_enum import FindingStateEnum
from ..models.finding_subject_kind_enum import FindingSubjectKindEnum
from ..models.finding_verification_enum import FindingVerificationEnum
from ..models.handoff_finding_severity_enum import HandoffFindingSeverityEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Finding")

_WIRE_NAMES = camel_names(
    "Id",
    "State",
    "SubjectKind",
    "Severity",
    "Scenario",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "RequiredFix",
    "Evidence",
    "File",
    "Line",
    "SubjectMissionId",
    "SubjectSlice",
    "SubjectArtifactId",
    "AuthorEmployeeId",
    "AuthorEmployeeName",
    "AuthorMissionId",
    "AuthorUserId",
    "AddresseeEmployeeId",
    "AddresseeEmployeeName",
    "AddresseeUserId",
    "VoyageId",
    "VesselId",
    "Disposition",
    "DispositionReason",
    "CommitHash",
    "DeferredObjectiveId",
    "DuplicateOfFindingId",
    "DisposedMissionId",
    "DisposedUtc",
    "Verification",
    "VerificationEvidence",
    "VerifiedUtc",
    "DisputeUpheld",
    "Upheld",
    "AmendmentMissionId",
    "SourceKey",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
    "ClosedUtc",
)


@_attrs_define
class Finding:
    """
    Attributes:
        id (str):
        state (FindingStateEnum):
        subject_kind (FindingSubjectKindEnum):
        severity (HandoffFindingSeverityEnum):
        scenario (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        required_fix (None | str | Unset):
        evidence (None | str | Unset):
        file (None | str | Unset):
        line (int | None | Unset):
        subject_mission_id (None | str | Unset):
        subject_slice (int | None | Unset):
        subject_artifact_id (None | str | Unset):
        author_employee_id (None | str | Unset):
        author_employee_name (None | str | Unset):
        author_mission_id (None | str | Unset):
        author_user_id (None | str | Unset):
        addressee_employee_id (None | str | Unset):
        addressee_employee_name (None | str | Unset):
        addressee_user_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        disposition (FindingDispositionEnum | None | Unset):
        disposition_reason (None | str | Unset):
        commit_hash (None | str | Unset):
        deferred_objective_id (None | str | Unset):
        duplicate_of_finding_id (None | str | Unset):
        disposed_mission_id (None | str | Unset):
        disposed_utc (datetime.datetime | None | Unset):
        verification (FindingVerificationEnum | None | Unset):
        verification_evidence (None | str | Unset):
        verified_utc (datetime.datetime | None | Unset):
        dispute_upheld (bool | None | Unset):
        upheld (bool | None | Unset):
        amendment_mission_id (None | str | Unset):
        source_key (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
        closed_utc (datetime.datetime | None | Unset):
    """

    id: str
    state: FindingStateEnum
    subject_kind: FindingSubjectKindEnum
    severity: HandoffFindingSeverityEnum
    scenario: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    required_fix: None | str | Unset = UNSET
    evidence: None | str | Unset = UNSET
    file: None | str | Unset = UNSET
    line: int | None | Unset = UNSET
    subject_mission_id: None | str | Unset = UNSET
    subject_slice: int | None | Unset = UNSET
    subject_artifact_id: None | str | Unset = UNSET
    author_employee_id: None | str | Unset = UNSET
    author_employee_name: None | str | Unset = UNSET
    author_mission_id: None | str | Unset = UNSET
    author_user_id: None | str | Unset = UNSET
    addressee_employee_id: None | str | Unset = UNSET
    addressee_employee_name: None | str | Unset = UNSET
    addressee_user_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    disposition: FindingDispositionEnum | None | Unset = UNSET
    disposition_reason: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    deferred_objective_id: None | str | Unset = UNSET
    duplicate_of_finding_id: None | str | Unset = UNSET
    disposed_mission_id: None | str | Unset = UNSET
    disposed_utc: datetime.datetime | None | Unset = UNSET
    verification: FindingVerificationEnum | None | Unset = UNSET
    verification_evidence: None | str | Unset = UNSET
    verified_utc: datetime.datetime | None | Unset = UNSET
    dispute_upheld: bool | None | Unset = UNSET
    upheld: bool | None | Unset = UNSET
    amendment_mission_id: None | str | Unset = UNSET
    source_key: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    closed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        state = self.state.value

        subject_kind = self.subject_kind.value

        severity = self.severity.value

        scenario = self.scenario

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        required_fix: None | str | Unset
        if isinstance(self.required_fix, Unset):
            required_fix = UNSET
        else:
            required_fix = self.required_fix

        evidence: None | str | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        else:
            evidence = self.evidence

        file: None | str | Unset
        if isinstance(self.file, Unset):
            file = UNSET
        else:
            file = self.file

        line: int | None | Unset
        if isinstance(self.line, Unset):
            line = UNSET
        else:
            line = self.line

        subject_mission_id: None | str | Unset
        if isinstance(self.subject_mission_id, Unset):
            subject_mission_id = UNSET
        else:
            subject_mission_id = self.subject_mission_id

        subject_slice: int | None | Unset
        if isinstance(self.subject_slice, Unset):
            subject_slice = UNSET
        else:
            subject_slice = self.subject_slice

        subject_artifact_id: None | str | Unset
        if isinstance(self.subject_artifact_id, Unset):
            subject_artifact_id = UNSET
        else:
            subject_artifact_id = self.subject_artifact_id

        author_employee_id: None | str | Unset
        if isinstance(self.author_employee_id, Unset):
            author_employee_id = UNSET
        else:
            author_employee_id = self.author_employee_id

        author_employee_name: None | str | Unset
        if isinstance(self.author_employee_name, Unset):
            author_employee_name = UNSET
        else:
            author_employee_name = self.author_employee_name

        author_mission_id: None | str | Unset
        if isinstance(self.author_mission_id, Unset):
            author_mission_id = UNSET
        else:
            author_mission_id = self.author_mission_id

        author_user_id: None | str | Unset
        if isinstance(self.author_user_id, Unset):
            author_user_id = UNSET
        else:
            author_user_id = self.author_user_id

        addressee_employee_id: None | str | Unset
        if isinstance(self.addressee_employee_id, Unset):
            addressee_employee_id = UNSET
        else:
            addressee_employee_id = self.addressee_employee_id

        addressee_employee_name: None | str | Unset
        if isinstance(self.addressee_employee_name, Unset):
            addressee_employee_name = UNSET
        else:
            addressee_employee_name = self.addressee_employee_name

        addressee_user_id: None | str | Unset
        if isinstance(self.addressee_user_id, Unset):
            addressee_user_id = UNSET
        else:
            addressee_user_id = self.addressee_user_id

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

        disposition: None | str | Unset
        if isinstance(self.disposition, Unset):
            disposition = UNSET
        elif isinstance(self.disposition, FindingDispositionEnum):
            disposition = self.disposition.value
        else:
            disposition = self.disposition

        disposition_reason: None | str | Unset
        if isinstance(self.disposition_reason, Unset):
            disposition_reason = UNSET
        else:
            disposition_reason = self.disposition_reason

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        deferred_objective_id: None | str | Unset
        if isinstance(self.deferred_objective_id, Unset):
            deferred_objective_id = UNSET
        else:
            deferred_objective_id = self.deferred_objective_id

        duplicate_of_finding_id: None | str | Unset
        if isinstance(self.duplicate_of_finding_id, Unset):
            duplicate_of_finding_id = UNSET
        else:
            duplicate_of_finding_id = self.duplicate_of_finding_id

        disposed_mission_id: None | str | Unset
        if isinstance(self.disposed_mission_id, Unset):
            disposed_mission_id = UNSET
        else:
            disposed_mission_id = self.disposed_mission_id

        disposed_utc: None | str | Unset
        if isinstance(self.disposed_utc, Unset):
            disposed_utc = UNSET
        elif isinstance(self.disposed_utc, datetime.datetime):
            disposed_utc = utc_text(self.disposed_utc)
        else:
            disposed_utc = self.disposed_utc

        verification: None | str | Unset
        if isinstance(self.verification, Unset):
            verification = UNSET
        elif isinstance(self.verification, FindingVerificationEnum):
            verification = self.verification.value
        else:
            verification = self.verification

        verification_evidence: None | str | Unset
        if isinstance(self.verification_evidence, Unset):
            verification_evidence = UNSET
        else:
            verification_evidence = self.verification_evidence

        verified_utc: None | str | Unset
        if isinstance(self.verified_utc, Unset):
            verified_utc = UNSET
        elif isinstance(self.verified_utc, datetime.datetime):
            verified_utc = utc_text(self.verified_utc)
        else:
            verified_utc = self.verified_utc

        dispute_upheld: bool | None | Unset
        if isinstance(self.dispute_upheld, Unset):
            dispute_upheld = UNSET
        else:
            dispute_upheld = self.dispute_upheld

        upheld: bool | None | Unset
        if isinstance(self.upheld, Unset):
            upheld = UNSET
        else:
            upheld = self.upheld

        amendment_mission_id: None | str | Unset
        if isinstance(self.amendment_mission_id, Unset):
            amendment_mission_id = UNSET
        else:
            amendment_mission_id = self.amendment_mission_id

        source_key: None | str | Unset
        if isinstance(self.source_key, Unset):
            source_key = UNSET
        else:
            source_key = self.source_key

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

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

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        closed_utc: None | str | Unset
        if isinstance(self.closed_utc, Unset):
            closed_utc = UNSET
        elif isinstance(self.closed_utc, datetime.datetime):
            closed_utc = utc_text(self.closed_utc)
        else:
            closed_utc = self.closed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "State": state,
                "SubjectKind": subject_kind,
                "Severity": severity,
                "Scenario": scenario,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if required_fix is not UNSET:
            field_dict["RequiredFix"] = required_fix
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence
        if file is not UNSET:
            field_dict["File"] = file
        if line is not UNSET:
            field_dict["Line"] = line
        if subject_mission_id is not UNSET:
            field_dict["SubjectMissionId"] = subject_mission_id
        if subject_slice is not UNSET:
            field_dict["SubjectSlice"] = subject_slice
        if subject_artifact_id is not UNSET:
            field_dict["SubjectArtifactId"] = subject_artifact_id
        if author_employee_id is not UNSET:
            field_dict["AuthorEmployeeId"] = author_employee_id
        if author_employee_name is not UNSET:
            field_dict["AuthorEmployeeName"] = author_employee_name
        if author_mission_id is not UNSET:
            field_dict["AuthorMissionId"] = author_mission_id
        if author_user_id is not UNSET:
            field_dict["AuthorUserId"] = author_user_id
        if addressee_employee_id is not UNSET:
            field_dict["AddresseeEmployeeId"] = addressee_employee_id
        if addressee_employee_name is not UNSET:
            field_dict["AddresseeEmployeeName"] = addressee_employee_name
        if addressee_user_id is not UNSET:
            field_dict["AddresseeUserId"] = addressee_user_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if disposition is not UNSET:
            field_dict["Disposition"] = disposition
        if disposition_reason is not UNSET:
            field_dict["DispositionReason"] = disposition_reason
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if deferred_objective_id is not UNSET:
            field_dict["DeferredObjectiveId"] = deferred_objective_id
        if duplicate_of_finding_id is not UNSET:
            field_dict["DuplicateOfFindingId"] = duplicate_of_finding_id
        if disposed_mission_id is not UNSET:
            field_dict["DisposedMissionId"] = disposed_mission_id
        if disposed_utc is not UNSET:
            field_dict["DisposedUtc"] = disposed_utc
        if verification is not UNSET:
            field_dict["Verification"] = verification
        if verification_evidence is not UNSET:
            field_dict["VerificationEvidence"] = verification_evidence
        if verified_utc is not UNSET:
            field_dict["VerifiedUtc"] = verified_utc
        if dispute_upheld is not UNSET:
            field_dict["DisputeUpheld"] = dispute_upheld
        if upheld is not UNSET:
            field_dict["Upheld"] = upheld
        if amendment_mission_id is not UNSET:
            field_dict["AmendmentMissionId"] = amendment_mission_id
        if source_key is not UNSET:
            field_dict["SourceKey"] = source_key
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if closed_utc is not UNSET:
            field_dict["ClosedUtc"] = closed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        state = FindingStateEnum(d.pop("State"))

        subject_kind = FindingSubjectKindEnum(d.pop("SubjectKind"))

        severity = HandoffFindingSeverityEnum(d.pop("Severity"))

        scenario = d.pop("Scenario")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_required_fix(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        required_fix = _parse_required_fix(d.pop("RequiredFix", UNSET))

        def _parse_evidence(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        def _parse_file(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file = _parse_file(d.pop("File", UNSET))

        def _parse_line(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        line = _parse_line(d.pop("Line", UNSET))

        def _parse_subject_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_mission_id = _parse_subject_mission_id(d.pop("SubjectMissionId", UNSET))

        def _parse_subject_slice(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        subject_slice = _parse_subject_slice(d.pop("SubjectSlice", UNSET))

        def _parse_subject_artifact_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_artifact_id = _parse_subject_artifact_id(d.pop("SubjectArtifactId", UNSET))

        def _parse_author_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_employee_id = _parse_author_employee_id(d.pop("AuthorEmployeeId", UNSET))

        def _parse_author_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_employee_name = _parse_author_employee_name(d.pop("AuthorEmployeeName", UNSET))

        def _parse_author_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_mission_id = _parse_author_mission_id(d.pop("AuthorMissionId", UNSET))

        def _parse_author_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_user_id = _parse_author_user_id(d.pop("AuthorUserId", UNSET))

        def _parse_addressee_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        addressee_employee_id = _parse_addressee_employee_id(d.pop("AddresseeEmployeeId", UNSET))

        def _parse_addressee_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        addressee_employee_name = _parse_addressee_employee_name(d.pop("AddresseeEmployeeName", UNSET))

        def _parse_addressee_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        addressee_user_id = _parse_addressee_user_id(d.pop("AddresseeUserId", UNSET))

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

        def _parse_disposition(data: object) -> FindingDispositionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposition_type_0 = FindingDispositionEnum(data)

                return disposition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FindingDispositionEnum | None | Unset, data)

        disposition = _parse_disposition(d.pop("Disposition", UNSET))

        def _parse_disposition_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        disposition_reason = _parse_disposition_reason(d.pop("DispositionReason", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_deferred_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deferred_objective_id = _parse_deferred_objective_id(d.pop("DeferredObjectiveId", UNSET))

        def _parse_duplicate_of_finding_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        duplicate_of_finding_id = _parse_duplicate_of_finding_id(d.pop("DuplicateOfFindingId", UNSET))

        def _parse_disposed_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        disposed_mission_id = _parse_disposed_mission_id(d.pop("DisposedMissionId", UNSET))

        def _parse_disposed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                disposed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return disposed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        disposed_utc = _parse_disposed_utc(d.pop("DisposedUtc", UNSET))

        def _parse_verification(data: object) -> FindingVerificationEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                verification_type_0 = FindingVerificationEnum(data)

                return verification_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FindingVerificationEnum | None | Unset, data)

        verification = _parse_verification(d.pop("Verification", UNSET))

        def _parse_verification_evidence(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verification_evidence = _parse_verification_evidence(d.pop("VerificationEvidence", UNSET))

        def _parse_verified_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                verified_utc_type_0 = datetime.datetime.fromisoformat(data)

                return verified_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        verified_utc = _parse_verified_utc(d.pop("VerifiedUtc", UNSET))

        def _parse_dispute_upheld(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        dispute_upheld = _parse_dispute_upheld(d.pop("DisputeUpheld", UNSET))

        def _parse_upheld(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        upheld = _parse_upheld(d.pop("Upheld", UNSET))

        def _parse_amendment_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        amendment_mission_id = _parse_amendment_mission_id(d.pop("AmendmentMissionId", UNSET))

        def _parse_source_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_key = _parse_source_key(d.pop("SourceKey", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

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

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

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

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_closed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                closed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return closed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        closed_utc = _parse_closed_utc(d.pop("ClosedUtc", UNSET))

        finding = cls(
            id=id,
            state=state,
            subject_kind=subject_kind,
            severity=severity,
            scenario=scenario,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            required_fix=required_fix,
            evidence=evidence,
            file=file,
            line=line,
            subject_mission_id=subject_mission_id,
            subject_slice=subject_slice,
            subject_artifact_id=subject_artifact_id,
            author_employee_id=author_employee_id,
            author_employee_name=author_employee_name,
            author_mission_id=author_mission_id,
            author_user_id=author_user_id,
            addressee_employee_id=addressee_employee_id,
            addressee_employee_name=addressee_employee_name,
            addressee_user_id=addressee_user_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            disposition=disposition,
            disposition_reason=disposition_reason,
            commit_hash=commit_hash,
            deferred_objective_id=deferred_objective_id,
            duplicate_of_finding_id=duplicate_of_finding_id,
            disposed_mission_id=disposed_mission_id,
            disposed_utc=disposed_utc,
            verification=verification,
            verification_evidence=verification_evidence,
            verified_utc=verified_utc,
            dispute_upheld=dispute_upheld,
            upheld=upheld,
            amendment_mission_id=amendment_mission_id,
            source_key=source_key,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
            closed_utc=closed_utc,
        )

        finding.additional_properties = d
        return finding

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
