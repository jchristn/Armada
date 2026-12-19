from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.stage_submission_kind_enum import StageSubmissionKindEnum
from ..models.stage_submission_source_enum import StageSubmissionSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.stage_submission_envelope import StageSubmissionEnvelope


T = TypeVar("T", bound="StageSubmission")

_WIRE_NAMES = camel_names(
    "Id",
    "MissionId",
    "AttemptId",
    "EmployeeName",
    "Kind",
    "Source",
    "Submission",
    "FindingIds",
    "CreatedUtc",
    "TenantId",
    "EmployeeId",
)


@_attrs_define
class StageSubmission:
    """
    Attributes:
        id (str):
        mission_id (str):
        attempt_id (str):
        employee_name (str):
        kind (StageSubmissionKindEnum):
        source (StageSubmissionSourceEnum):
        submission (StageSubmissionEnvelope):
        finding_ids (list[str]):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        employee_id (None | str | Unset):
    """

    id: str
    mission_id: str
    attempt_id: str
    employee_name: str
    kind: StageSubmissionKindEnum
    source: StageSubmissionSourceEnum
    submission: StageSubmissionEnvelope
    finding_ids: list[str]
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        mission_id = self.mission_id

        attempt_id = self.attempt_id

        employee_name = self.employee_name

        kind = self.kind.value

        source = self.source.value

        submission = self.submission.to_dict()

        finding_ids = self.finding_ids

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "MissionId": mission_id,
                "AttemptId": attempt_id,
                "EmployeeName": employee_name,
                "Kind": kind,
                "Source": source,
                "Submission": submission,
                "FindingIds": finding_ids,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_submission_envelope import StageSubmissionEnvelope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        mission_id = d.pop("MissionId")

        attempt_id = d.pop("AttemptId")

        employee_name = d.pop("EmployeeName")

        kind = StageSubmissionKindEnum(d.pop("Kind"))

        source = StageSubmissionSourceEnum(d.pop("Source"))

        submission = StageSubmissionEnvelope.from_dict(d.pop("Submission"))

        finding_ids = cast(list[str], d.pop("FindingIds"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        stage_submission = cls(
            id=id,
            mission_id=mission_id,
            attempt_id=attempt_id,
            employee_name=employee_name,
            kind=kind,
            source=source,
            submission=submission,
            finding_ids=finding_ids,
            created_utc=created_utc,
            tenant_id=tenant_id,
            employee_id=employee_id,
        )

        stage_submission.additional_properties = d
        return stage_submission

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
