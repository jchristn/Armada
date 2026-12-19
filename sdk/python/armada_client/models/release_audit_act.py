from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_audit_act_kind_enum import ReleaseAuditActKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ReleaseAuditAct")

_WIRE_NAMES = camel_names(
    "Kind",
    "Summary",
    "OccurredUtc",
    "Outcome",
    "PersonId",
    "PersonName",
    "EmployeeId",
    "EmployeeName",
    "RevisionId",
    "MissionId",
    "GrantId",
    "SecretName",
    "HostId",
    "Hash",
    "Url",
    "ReferenceId",
)


@_attrs_define
class ReleaseAuditAct:
    """
    Attributes:
        kind (ReleaseAuditActKindEnum):
        summary (str):
        occurred_utc (datetime.datetime):
        outcome (None | str | Unset):
        person_id (None | str | Unset):
        person_name (None | str | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        revision_id (None | str | Unset):
        mission_id (None | str | Unset):
        grant_id (None | str | Unset):
        secret_name (None | str | Unset):
        host_id (None | str | Unset):
        hash_ (None | str | Unset):
        url (None | str | Unset):
        reference_id (None | str | Unset):
    """

    kind: ReleaseAuditActKindEnum
    summary: str
    occurred_utc: datetime.datetime
    outcome: None | str | Unset = UNSET
    person_id: None | str | Unset = UNSET
    person_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    grant_id: None | str | Unset = UNSET
    secret_name: None | str | Unset = UNSET
    host_id: None | str | Unset = UNSET
    hash_: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    reference_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        summary = self.summary

        occurred_utc = utc_text(self.occurred_utc)

        outcome: None | str | Unset
        if isinstance(self.outcome, Unset):
            outcome = UNSET
        else:
            outcome = self.outcome

        person_id: None | str | Unset
        if isinstance(self.person_id, Unset):
            person_id = UNSET
        else:
            person_id = self.person_id

        person_name: None | str | Unset
        if isinstance(self.person_name, Unset):
            person_name = UNSET
        else:
            person_name = self.person_name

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

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        grant_id: None | str | Unset
        if isinstance(self.grant_id, Unset):
            grant_id = UNSET
        else:
            grant_id = self.grant_id

        secret_name: None | str | Unset
        if isinstance(self.secret_name, Unset):
            secret_name = UNSET
        else:
            secret_name = self.secret_name

        host_id: None | str | Unset
        if isinstance(self.host_id, Unset):
            host_id = UNSET
        else:
            host_id = self.host_id

        hash_: None | str | Unset
        if isinstance(self.hash_, Unset):
            hash_ = UNSET
        else:
            hash_ = self.hash_

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        reference_id: None | str | Unset
        if isinstance(self.reference_id, Unset):
            reference_id = UNSET
        else:
            reference_id = self.reference_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Summary": summary,
                "OccurredUtc": occurred_utc,
            }
        )
        if outcome is not UNSET:
            field_dict["Outcome"] = outcome
        if person_id is not UNSET:
            field_dict["PersonId"] = person_id
        if person_name is not UNSET:
            field_dict["PersonName"] = person_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if grant_id is not UNSET:
            field_dict["GrantId"] = grant_id
        if secret_name is not UNSET:
            field_dict["SecretName"] = secret_name
        if host_id is not UNSET:
            field_dict["HostId"] = host_id
        if hash_ is not UNSET:
            field_dict["Hash"] = hash_
        if url is not UNSET:
            field_dict["Url"] = url
        if reference_id is not UNSET:
            field_dict["ReferenceId"] = reference_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = ReleaseAuditActKindEnum(d.pop("Kind"))

        summary = d.pop("Summary")

        occurred_utc = datetime.datetime.fromisoformat(d.pop("OccurredUtc"))

        def _parse_outcome(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        outcome = _parse_outcome(d.pop("Outcome", UNSET))

        def _parse_person_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        person_id = _parse_person_id(d.pop("PersonId", UNSET))

        def _parse_person_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        person_name = _parse_person_name(d.pop("PersonName", UNSET))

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

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_grant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        grant_id = _parse_grant_id(d.pop("GrantId", UNSET))

        def _parse_secret_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_name = _parse_secret_name(d.pop("SecretName", UNSET))

        def _parse_host_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_id = _parse_host_id(d.pop("HostId", UNSET))

        def _parse_hash_(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hash_ = _parse_hash_(d.pop("Hash", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_reference_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reference_id = _parse_reference_id(d.pop("ReferenceId", UNSET))

        release_audit_act = cls(
            kind=kind,
            summary=summary,
            occurred_utc=occurred_utc,
            outcome=outcome,
            person_id=person_id,
            person_name=person_name,
            employee_id=employee_id,
            employee_name=employee_name,
            revision_id=revision_id,
            mission_id=mission_id,
            grant_id=grant_id,
            secret_name=secret_name,
            host_id=host_id,
            hash_=hash_,
            url=url,
            reference_id=reference_id,
        )

        release_audit_act.additional_properties = d
        return release_audit_act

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
