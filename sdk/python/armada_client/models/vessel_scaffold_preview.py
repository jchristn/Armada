from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.vessel_scaffold_outcome_enum import VesselScaffoldOutcomeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_decision import AuthorityDecision
    from ..models.vessel_scaffold_request import VesselScaffoldRequest


T = TypeVar("T", bound="VesselScaffoldPreview")

_WIRE_NAMES = camel_names(
    "Outcome",
    "Request",
    "Problems",
    "Message",
    "Host",
    "RemoteUrl",
    "AuthorityItemId",
    "Decision",
)


@_attrs_define
class VesselScaffoldPreview:
    """
    Attributes:
        outcome (VesselScaffoldOutcomeEnum):
        request (VesselScaffoldRequest):
        problems (list[str]):
        message (str):
        host (None | str | Unset):
        remote_url (None | str | Unset):
        authority_item_id (None | str | Unset):
        decision (AuthorityDecision | None | Unset):
    """

    outcome: VesselScaffoldOutcomeEnum
    request: VesselScaffoldRequest
    problems: list[str]
    message: str
    host: None | str | Unset = UNSET
    remote_url: None | str | Unset = UNSET
    authority_item_id: None | str | Unset = UNSET
    decision: AuthorityDecision | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415

        outcome = self.outcome.value

        request = self.request.to_dict()

        problems = self.problems

        message = self.message

        host: None | str | Unset
        if isinstance(self.host, Unset):
            host = UNSET
        else:
            host = self.host

        remote_url: None | str | Unset
        if isinstance(self.remote_url, Unset):
            remote_url = UNSET
        else:
            remote_url = self.remote_url

        authority_item_id: None | str | Unset
        if isinstance(self.authority_item_id, Unset):
            authority_item_id = UNSET
        else:
            authority_item_id = self.authority_item_id

        decision: dict[str, Any] | None | Unset
        if isinstance(self.decision, Unset):
            decision = UNSET
        elif isinstance(self.decision, AuthorityDecision):
            decision = self.decision.to_dict()
        else:
            decision = self.decision

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "Request": request,
                "Problems": problems,
                "Message": message,
            }
        )
        if host is not UNSET:
            field_dict["Host"] = host
        if remote_url is not UNSET:
            field_dict["RemoteUrl"] = remote_url
        if authority_item_id is not UNSET:
            field_dict["AuthorityItemId"] = authority_item_id
        if decision is not UNSET:
            field_dict["Decision"] = decision

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_decision import AuthorityDecision  # noqa: PLC0415
        from ..models.vessel_scaffold_request import VesselScaffoldRequest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = VesselScaffoldOutcomeEnum(d.pop("Outcome"))

        request = VesselScaffoldRequest.from_dict(d.pop("Request"))

        problems = cast(list[str], d.pop("Problems"))

        message = d.pop("Message")

        def _parse_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host = _parse_host(d.pop("Host", UNSET))

        def _parse_remote_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        remote_url = _parse_remote_url(d.pop("RemoteUrl", UNSET))

        def _parse_authority_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        authority_item_id = _parse_authority_item_id(d.pop("AuthorityItemId", UNSET))

        def _parse_decision(data: object) -> AuthorityDecision | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                decision_type_0 = AuthorityDecision.from_dict(data)

                return decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityDecision | None | Unset, data)

        decision = _parse_decision(d.pop("Decision", UNSET))

        vessel_scaffold_preview = cls(
            outcome=outcome,
            request=request,
            problems=problems,
            message=message,
            host=host,
            remote_url=remote_url,
            authority_item_id=authority_item_id,
            decision=decision,
        )

        vessel_scaffold_preview.additional_properties = d
        return vessel_scaffold_preview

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
