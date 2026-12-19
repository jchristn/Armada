from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.manifest_inverse_kind_enum import ManifestInverseKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_card_overrides import AgentCardOverrides
    from ..models.employee_envelope_request import EmployeeEnvelopeRequest
    from ..models.standing_order_definition import StandingOrderDefinition


T = TypeVar("T", bound="ManifestInverse")

_WIRE_NAMES = camel_names(
    "Kind",
    "RestoresPlace",
    "Shared",
    "EmployeeId",
    "RevisionNumber",
    "AppliedRevisionId",
    "Title",
    "Description",
    "ParentEmployeeId",
    "ItemId",
    "TemplateName",
    "TemplateContent",
    "AppliedContentHash",
    "Skills",
    "Card",
    "StandingOrder",
    "Envelope",
)


@_attrs_define
class ManifestInverse:
    """
    Attributes:
        kind (ManifestInverseKindEnum):
        restores_place (bool):
        shared (bool):
        employee_id (None | str | Unset):
        revision_number (int | None | Unset):
        applied_revision_id (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        parent_employee_id (None | str | Unset):
        item_id (None | str | Unset):
        template_name (None | str | Unset):
        template_content (None | str | Unset):
        applied_content_hash (None | str | Unset):
        skills (list[str] | None | Unset):
        card (AgentCardOverrides | None | Unset):
        standing_order (None | StandingOrderDefinition | Unset):
        envelope (EmployeeEnvelopeRequest | None | Unset):
    """

    kind: ManifestInverseKindEnum
    restores_place: bool
    shared: bool
    employee_id: None | str | Unset = UNSET
    revision_number: int | None | Unset = UNSET
    applied_revision_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    parent_employee_id: None | str | Unset = UNSET
    item_id: None | str | Unset = UNSET
    template_name: None | str | Unset = UNSET
    template_content: None | str | Unset = UNSET
    applied_content_hash: None | str | Unset = UNSET
    skills: list[str] | None | Unset = UNSET
    card: AgentCardOverrides | None | Unset = UNSET
    standing_order: None | StandingOrderDefinition | Unset = UNSET
    envelope: EmployeeEnvelopeRequest | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.agent_card_overrides import AgentCardOverrides  # noqa: PLC0415
        from ..models.employee_envelope_request import EmployeeEnvelopeRequest  # noqa: PLC0415
        from ..models.standing_order_definition import StandingOrderDefinition  # noqa: PLC0415

        kind = self.kind.value

        restores_place = self.restores_place

        shared = self.shared

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        revision_number: int | None | Unset
        if isinstance(self.revision_number, Unset):
            revision_number = UNSET
        else:
            revision_number = self.revision_number

        applied_revision_id: None | str | Unset
        if isinstance(self.applied_revision_id, Unset):
            applied_revision_id = UNSET
        else:
            applied_revision_id = self.applied_revision_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        parent_employee_id: None | str | Unset
        if isinstance(self.parent_employee_id, Unset):
            parent_employee_id = UNSET
        else:
            parent_employee_id = self.parent_employee_id

        item_id: None | str | Unset
        if isinstance(self.item_id, Unset):
            item_id = UNSET
        else:
            item_id = self.item_id

        template_name: None | str | Unset
        if isinstance(self.template_name, Unset):
            template_name = UNSET
        else:
            template_name = self.template_name

        template_content: None | str | Unset
        if isinstance(self.template_content, Unset):
            template_content = UNSET
        else:
            template_content = self.template_content

        applied_content_hash: None | str | Unset
        if isinstance(self.applied_content_hash, Unset):
            applied_content_hash = UNSET
        else:
            applied_content_hash = self.applied_content_hash

        skills: list[str] | None | Unset
        if isinstance(self.skills, Unset):
            skills = UNSET
        elif isinstance(self.skills, list):
            skills = self.skills

        else:
            skills = self.skills

        card: dict[str, Any] | None | Unset
        if isinstance(self.card, Unset):
            card = UNSET
        elif isinstance(self.card, AgentCardOverrides):
            card = self.card.to_dict()
        else:
            card = self.card

        standing_order: dict[str, Any] | None | Unset
        if isinstance(self.standing_order, Unset):
            standing_order = UNSET
        elif isinstance(self.standing_order, StandingOrderDefinition):
            standing_order = self.standing_order.to_dict()
        else:
            standing_order = self.standing_order

        envelope: dict[str, Any] | None | Unset
        if isinstance(self.envelope, Unset):
            envelope = UNSET
        elif isinstance(self.envelope, EmployeeEnvelopeRequest):
            envelope = self.envelope.to_dict()
        else:
            envelope = self.envelope

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "RestoresPlace": restores_place,
                "Shared": shared,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_number is not UNSET:
            field_dict["RevisionNumber"] = revision_number
        if applied_revision_id is not UNSET:
            field_dict["AppliedRevisionId"] = applied_revision_id
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if parent_employee_id is not UNSET:
            field_dict["ParentEmployeeId"] = parent_employee_id
        if item_id is not UNSET:
            field_dict["ItemId"] = item_id
        if template_name is not UNSET:
            field_dict["TemplateName"] = template_name
        if template_content is not UNSET:
            field_dict["TemplateContent"] = template_content
        if applied_content_hash is not UNSET:
            field_dict["AppliedContentHash"] = applied_content_hash
        if skills is not UNSET:
            field_dict["Skills"] = skills
        if card is not UNSET:
            field_dict["Card"] = card
        if standing_order is not UNSET:
            field_dict["StandingOrder"] = standing_order
        if envelope is not UNSET:
            field_dict["Envelope"] = envelope

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_card_overrides import AgentCardOverrides  # noqa: PLC0415
        from ..models.employee_envelope_request import EmployeeEnvelopeRequest  # noqa: PLC0415
        from ..models.standing_order_definition import StandingOrderDefinition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = ManifestInverseKindEnum(d.pop("Kind"))

        restores_place = d.pop("RestoresPlace")

        shared = d.pop("Shared")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_revision_number(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        revision_number = _parse_revision_number(d.pop("RevisionNumber", UNSET))

        def _parse_applied_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        applied_revision_id = _parse_applied_revision_id(d.pop("AppliedRevisionId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_parent_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_employee_id = _parse_parent_employee_id(d.pop("ParentEmployeeId", UNSET))

        def _parse_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        item_id = _parse_item_id(d.pop("ItemId", UNSET))

        def _parse_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template_name = _parse_template_name(d.pop("TemplateName", UNSET))

        def _parse_template_content(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template_content = _parse_template_content(d.pop("TemplateContent", UNSET))

        def _parse_applied_content_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        applied_content_hash = _parse_applied_content_hash(d.pop("AppliedContentHash", UNSET))

        def _parse_skills(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                skills_type_0 = cast(list[str], data)

                return skills_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        skills = _parse_skills(d.pop("Skills", UNSET))

        def _parse_card(data: object) -> AgentCardOverrides | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                card_type_0 = AgentCardOverrides.from_dict(data)

                return card_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentCardOverrides | None | Unset, data)

        card = _parse_card(d.pop("Card", UNSET))

        def _parse_standing_order(data: object) -> None | StandingOrderDefinition | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                standing_order_type_0 = StandingOrderDefinition.from_dict(data)

                return standing_order_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingOrderDefinition | Unset, data)

        standing_order = _parse_standing_order(d.pop("StandingOrder", UNSET))

        def _parse_envelope(data: object) -> EmployeeEnvelopeRequest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                envelope_type_0 = EmployeeEnvelopeRequest.from_dict(data)

                return envelope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeeEnvelopeRequest | None | Unset, data)

        envelope = _parse_envelope(d.pop("Envelope", UNSET))

        manifest_inverse = cls(
            kind=kind,
            restores_place=restores_place,
            shared=shared,
            employee_id=employee_id,
            revision_number=revision_number,
            applied_revision_id=applied_revision_id,
            title=title,
            description=description,
            parent_employee_id=parent_employee_id,
            item_id=item_id,
            template_name=template_name,
            template_content=template_content,
            applied_content_hash=applied_content_hash,
            skills=skills,
            card=card,
            standing_order=standing_order,
            envelope=envelope,
        )

        manifest_inverse.additional_properties = d
        return manifest_inverse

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
